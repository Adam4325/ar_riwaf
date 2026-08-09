@echo off
REM Apply EF migrations: local | prod
REM Contoh:
REM   migrate-db.cmd local
REM   migrate-db.cmd prod
REM   migrate-db.cmd prod -SeedAdzan
setlocal
cd /d "%~dp0"
if "%~1"=="" (
  echo Usage: migrate-db.cmd local^|prod [-SeedAdzan]
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0migrate-db.ps1" %*
exit /b %ERRORLEVEL%
