@echo off
chcp 65001 >nul
title AgriTrace Platform - Server
cd /d "%~dp0App"

echo =====================================================================
echo   AGRITRACE PLATFORM - HE THONG TRUY XUAT NGUON GOC NONG SAN
echo =====================================================================
echo.
echo [1/2] Dang khoi dong may chu tai dia chi: http://localhost:5088
echo [2/2] Trinh duyet se tu dong mo sau 2 giay...
echo       (Giu cua so nay de duy tri may chu. Nhan Ctrl + C de dung)
echo.

start "" cmd /c "timeout /t 2 /nobreak >nul && start http://localhost:5088"

if exist "%~dp0Runtime\dotnet.exe" (
    set "DOTNET_ROOT=%~dp0Runtime"
    set "DOTNET_MULTILEVEL_LOOKUP=0"
    "%~dp0Runtime\dotnet.exe" "%~dp0App\AgriTraceSystem.dll" --urls=http://localhost:5088
) else (
    dotnet "%~dp0App\AgriTraceSystem.dll" --urls=http://localhost:5088
)

echo.
pause