$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$baseDir = "C:\xampp\htdocs\CRMRSG\CRMRSG.Desktop"
$setupDir = Join-Path $baseDir "Setup"
$payloadZip = Join-Path $setupDir "payload.zip"
$binRelease = Join-Path $baseDir "bin\Release"
$icoPath = Join-Path $baseDir "Resources\app.ico"

if (!(Test-Path $setupDir)) {
    New-Item -ItemType Directory -Path $setupDir -Force | Out-Null
}

Write-Host "1. Creando payload.zip con los binarios de CRM RSG..." -ForegroundColor Cyan
if (Test-Path $payloadZip) { Remove-Item -Force $payloadZip }
Compress-Archive -Path (Join-Path $binRelease "*") -DestinationPath $payloadZip -Force

Write-Host "2. Copiando icono de la aplicacion..." -ForegroundColor Cyan
Copy-Item $icoPath (Join-Path $setupDir "app.ico") -Force

Write-Host "Payload generado exitosamente." -ForegroundColor Green
