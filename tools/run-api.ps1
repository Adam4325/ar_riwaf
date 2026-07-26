# Jalankan API dengan menghentikan instance lama dulu (hindari DLL lock).
$ErrorActionPreference = 'SilentlyContinue'
Get-Process -Name 'AlRiwaf.Api' | Stop-Process -Force
Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" |
  Where-Object { $_.CommandLine -match 'AlRiwaf\.Api' } |
  ForEach-Object { Stop-Process -Id $_.ProcessId -Force }

$root = Split-Path $PSScriptRoot -Parent
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5046'
Set-Location $root
dotnet run --project "$root\api\AlRiwaf.Api.csproj" --no-launch-profile
