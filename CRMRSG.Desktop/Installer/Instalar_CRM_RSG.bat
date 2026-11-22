@echo off
setlocal EnableDelayedExpansion
title Instalador CRM RSG

echo ========================================================
echo                 INSTALADOR OFICIAL CRM RSG             
echo ========================================================
echo.
echo Instalando cliente de escritorio para CRM RSG...
echo.

set "TARGET_DIR=%LOCALAPPDATA%\Programs\CRM RSG"
set "SOURCE_DIR=%~dp0bin"

if not exist "!SOURCE_DIR!\CRM RSG.exe" (
    set "SOURCE_DIR=%~dp0..\bin\Release"
)

if not exist "!SOURCE_DIR!\CRM RSG.exe" (
    echo [ERROR] No se encontraron los archivos binarios compilados.
    echo Asegurese de descomprimir la carpeta antes de ejecutar el instalador.
    pause
    exit /b 1
)

if not exist "!TARGET_DIR!" mkdir "!TARGET_DIR!"

echo [1/3] Copiando archivos de la aplicacion...
xcopy /E /Y /I /Q "!SOURCE_DIR!\*" "!TARGET_DIR!\" >nul

echo [2/3] Creando acceso directo en el Escritorio y Menu Inicio...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ws = New-Object -ComObject WScript.Shell; $d = [System.Environment]::GetFolderPath('Desktop'); $s = $ws.CreateShortcut((Join-Path $d 'CRM RSG.lnk')); $s.TargetPath = '%LOCALAPPDATA%\Programs\CRM RSG\CRM RSG.exe'; $s.WorkingDirectory = '%LOCALAPPDATA%\Programs\CRM RSG'; $s.IconLocation = '%LOCALAPPDATA%\Programs\CRM RSG\Resources\app.ico'; $s.Save(); $p = [System.Environment]::GetFolderPath('Programs'); $m = Join-Path $p 'CRM RSG'; if (!(Test-Path $m)) { New-Item -ItemType Directory -Path $m -Force | Out-Null }; $sm = $ws.CreateShortcut((Join-Path $m 'CRM RSG.lnk')); $sm.TargetPath = '%LOCALAPPDATA%\Programs\CRM RSG\CRM RSG.exe'; $sm.WorkingDirectory = '%LOCALAPPDATA%\Programs\CRM RSG'; $sm.IconLocation = '%LOCALAPPDATA%\Programs\CRM RSG\Resources\app.ico'; $sm.Save();"

echo [3/3] Iniciando aplicacion...
start "" "!TARGET_DIR!\CRM RSG.exe"

echo.
echo ========================================================
echo         INSTALACION COMPLETADA EXITOSAMENTE             
echo ========================================================
echo.
echo El acceso directo 'CRM RSG' ha sido creado en su Escritorio.
timeout /t 3 >nul
exit /b 0
