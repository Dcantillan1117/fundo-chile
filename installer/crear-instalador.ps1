# Compila Fundo Chile y arma el instalador FundoChile-Setup-<versión>.exe en Build\Instalador.
# Uso (desde la raíz del repo):   powershell -ExecutionPolicy Bypass -File installer\crear-instalador.ps1 -Version 1.0
# Necesita: Unity 6000.3.28f1 y Inno Setup 6 (winget install JRSoftware.InnoSetup).
# Para que el juego compilado pueda jugar online, Assets\FundoChile\Resources\FundoConfig.json debe existir.
param([string]$Version = "1.0")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not (Test-Path $unity)) { throw "No encuentro Unity en $unity" }
if (-not $iscc) { throw "No encuentro Inno Setup 6. Instálalo con: winget install JRSoftware.InnoSetup" }
if (-not (Test-Path "$root\Assets\FundoChile\Resources\FundoConfig.json")) {
    Write-Warning "Falta FundoConfig.json: el instalador saldrá sin juego online (solo contra la máquina)."
}

Write-Host "1/2 Compilando el juego (sin abrir ventanas)..."
$log = Join-Path $env:TEMP "fundo-build.log"
& $unity -batchmode -quit -nographics -projectPath $root -executeMethod FundoChile.EditorTools.FundoBuild.BuildWindows -logFile $log | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Falló la compilación; revisa $log" }

Write-Host "2/2 Armando el instalador..."
& $iscc "/DAppVersion=$Version" "/Q" "$PSScriptRoot\FundoChile.iss"
if ($LASTEXITCODE -ne 0) { throw "Falló Inno Setup" }
Write-Host "Listo: $root\Build\Instalador\FundoChile-Setup-$Version.exe"
