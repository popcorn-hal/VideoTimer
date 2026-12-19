"""Run after build.ps1. Loopback only, no OBS needed."""
import base64,hashlib,json,socket,subprocess,struct,tempfile
from pathlib import Path
def digest(s):
    return base64.b64encode(hashlib.sha256(s.encode()).digest()).decode()
def send(op,**data):
    b=json.dumps(dict(op=op,d=data)).encode()
    c.sendall(b'\x81'+(bytes([len(b)]) if len(b)<126 else b'\x7e'+struct.pack('!H',len(b)))+b)
def read():
    a,n=f.read(2)
    assert a==129 and n&128
    n &= 127
    if n==126:n=int.from_bytes(f.read(2),'big')
    k=f.read(4)
    return json.loads(bytes(v^k[i%4] for i,v in enumerate(f.read(n))))
def state(s,path=None):
    send(5,eventType='RecordStateChanged',eventData=dict(outputState='OBS_WEBSOCKET_OUTPUT_'+s,outputPath=path))
def reply(active,ms=0,paused=False):
    r=read()['d']
    if r['requestType']=='GetRecordDirectory':
        send(7,requestId=r['requestId'],responseData=dict(recordDirectory=str(folder/('video' if active else 'previous'))))
        r=read()['d']
    assert r['requestType']=='GetRecordStatus'
    send(7,requestId=r['requestId'],responseData=dict(outputActive=active,outputDuration=ms,outputPaused=paused))
with socket.socket() as sock:
    sock.bind(('127.0.0.1',0))
    sock.listen()
    sock.settimeout(10)
    folder=Path(tempfile.mkdtemp())
    (folder/'video').mkdir()
    (folder/'previous').mkdir()
    proc=subprocess.Popen([str(Path(__file__).resolve().parents[1] / 'out' / 'Tests.exe'),str(sock.getsockname()[1]),str(folder)])
    try:
        c,_=sock.accept()
        c.settimeout(8)
        f=c.makefile('rb')
        headers={}
        f.readline()
        for line in iter(f.readline,b'\r\n'):
            k,v=line.decode().split(':',1)
            headers[k.lower()]=v.strip()
        accept=base64.b64encode(hashlib.sha1((headers['sec-websocket-key']+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').encode()).digest())
        c.sendall(b'HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: '+accept+b'\r\n\r\n')
        send(0,obsWebSocketVersion='5.5.0',rpcVersion=1,authentication=dict(salt='abc',challenge='123'))
        assert read()['d']['authentication']==digest(digest('testabc')+'123')
        send(2)
        reply(False)
        state('STARTED')
        reply(True,600000)
        state('PAUSED')
        reply(True,600100,True)
        state('RESUMED')
        reply(True,601000)
        state('STOPPING')
        reply(True,601200)
        import time
        time.sleep(.65)
        state('STOPPED',str(folder/'video'/'play.mkv'))
        assert proc.wait(timeout=8)==0
        txt=(folder/'video'/'play.txt').read_text(encoding='utf8')
        assert [f for f in folder.rglob('*') if f.is_file()]==[folder/'video'/'play.txt']
        assert txt.startswith('序号 | OBS时间轴 | 北京时间') and '+08:00' not in txt and '附加北京时间' not in txt
        assert '00:10:00' in txt and '00:10:01' in txt and '共 2 条' in txt
        print('PASS WebSocket',folder)
    finally:
        if proc.poll() is None:proc.kill()
