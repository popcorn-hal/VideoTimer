param([switch]$Test,[switch]$Screenshots)
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Install .NET Framework 4.8 on Windows x64.' }
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force -Path $out | Out-Null
function Invoke-BuildStep {
    param([string]$Program,[string[]]$Arguments)
    if ($Program -eq $csc) {
        $Arguments = @($Arguments | Where-Object { $_ -notlike "*.cs" }) + @($Arguments | Where-Object { $_ -like "*.cs" })
    }
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed ($LASTEXITCODE)" }
}
Push-Location -LiteralPath $out
try {
    $base = @('/nologo','/codepage:65001','/optimize+','/debug-','/platform:anycpu')
    Invoke-BuildStep $csc ($base + @('/out:MakeIcon.exe','..\tools\MakeIcon.cs'))
    Invoke-BuildStep '.\MakeIcon.exe'
    $core = $base + @('/r:System.Web.Extensions.dll','..\src\Session.cs','..\src\Obs.cs','..\src\Engine.cs','..\src\Chimes.cs')
    $gui = $core + @('/win32manifest:..\src\app.manifest','/win32icon:VideoTimer.ico','/r:System.Security.dll','..\src\Features.cs','..\src\Main.cs')
    Invoke-BuildStep $csc ($gui + @('/target:winexe','/out:VideoTimer.exe'))
    if ($Test) {
        Invoke-BuildStep $csc ($core + @('/out:Tests.exe','..\tests\Tests.cs'))
        Invoke-BuildStep '.\Tests.exe'
        Invoke-BuildStep $csc ($gui + @('/define:SMOKE','/out:Smoke.exe'))
        Invoke-BuildStep '.\Smoke.exe'
    }
    if ($Screenshots) {
        Invoke-BuildStep $csc ($gui + @('/define:PREVIEW','/out:Preview.exe'))
        Invoke-BuildStep '.\Preview.exe'
        foreach ($name in 'history','light','manual','connection','settings','shortcuts','close') {
            Copy-Item -LiteralPath "$name.png" -Destination "..\docs\images\$name.png"
        }
    }
    Write-Host 'Built out\VideoTimer.exe'
} finally { Pop-Location }

