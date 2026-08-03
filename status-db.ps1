# Cek status PostgreSQL lokal AL-RIWAF
# Usage: .\status-db.ps1
$ErrorActionPreference = 'Continue'
$bin = Join-Path $PSScriptRoot 'tools\pgsql\pgsql\bin'
$data = Join-Path $PSScriptRoot 'tools\pgsql\data'

Write-Host "=== AL-RIWAF PostgreSQL ===" -ForegroundColor Cyan
& "$bin\pg_ctl.exe" status -D $data
if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "Host     : 127.0.0.1"
    Write-Host "Port     : 5432"
    Write-Host "Database : alriwaf"
    Write-Host "User     : postgres"
    Write-Host "Password : (kosong)"
    Write-Host ""
    Write-Host "OK - database siap dipakai." -ForegroundColor Green
} else {
    Write-Host ""
    Write-Host "Database belum jalan. Jalankan: .\start-db.ps1" -ForegroundColor Yellow
}
