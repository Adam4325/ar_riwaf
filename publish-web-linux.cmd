@echo off
REM Publish WEB saja (linux-x64 self-contained)
REM Output: web\bin\Release\net9.0\linux-x64
setlocal EnableExtensions
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
  echo ERROR: dotnet tidak ditemukan di PATH.
  exit /b 1
)

set "OUT=%cd%\web\bin\Release\net9.0\linux-x64"

echo Publish WEB -c Release -r linux-x64 --self-contained true
echo Output: %OUT%
dotnet publish "web\AlRiwaf.Web.csproj" ^
  -c Release ^
  -r linux-x64 ^
  --self-contained true ^
  -o "%OUT%"
if errorlevel 1 exit /b 1

echo.
echo OK: %OUT%
exit /b 0
