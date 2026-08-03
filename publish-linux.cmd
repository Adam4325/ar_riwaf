@echo off
setlocal EnableExtensions
cd /d "%~dp0"

echo ========================================
echo  AL-RIWAF publish linux-x64 (self-contained)
echo ========================================
echo.

where dotnet >nul 2>&1
if errorlevel 1 (
  echo ERROR: dotnet tidak ditemukan di PATH.
  exit /b 1
)

echo [1/2] Publish WEB ...
dotnet publish "web\AlRiwaf.Web.csproj" ^
  -c Release ^
  -r linux-x64 ^
  --self-contained true ^
  -o "publish\web"
if errorlevel 1 (
  echo ERROR: publish WEB gagal.
  exit /b 1
)

echo.
echo [2/2] Publish API ...
dotnet publish "api\AlRiwaf.Api.csproj" ^
  -c Release ^
  -r linux-x64 ^
  --self-contained true ^
  -o "publish\api"
if errorlevel 1 (
  echo ERROR: publish API gagal.
  exit /b 1
)

echo.
echo ========================================
echo  SELESAI
echo ========================================
echo  Web : %cd%\publish\web
echo  API : %cd%\publish\api
echo.
echo  Upload folder itu ke server Linux, lalu:
echo    chmod +x AlRiwaf.Web AlRiwaf.Api
echo.
echo  Catatan: jaga folder uploads di server
echo  (jangan timpa wwwroot\uploads dengan kosong).
echo ========================================
exit /b 0
