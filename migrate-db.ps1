<#
.SYNOPSIS
  Apply EF Core migrations ke database local atau production.

.USAGE
  .\migrate-db.ps1 local
  .\migrate-db.ps1 prod
  .\migrate-db.ps1 prod -SeedAdzan

.NOTES
  Connection string diambil dari db-connections.local.ps1 (gitignored).
  Copy dari db-connections.local.ps1.example jika belum ada.
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('local', 'prod')]
    [string]$Target,

    [switch]$SeedAdzan
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
Set-Location $Root

$secrets = Join-Path $Root 'db-connections.local.ps1'
if (-not (Test-Path $secrets)) {
    Write-Host "ERROR: db-connections.local.ps1 belum ada." -ForegroundColor Red
    Write-Host "Copy db-connections.local.ps1.example -> db-connections.local.ps1 lalu isi connection string."
    exit 1
}

. $secrets

if (-not $DbConnections.ContainsKey($Target) -or [string]::IsNullOrWhiteSpace($DbConnections[$Target])) {
    Write-Host "ERROR: Connection '$Target' kosong di db-connections.local.ps1" -ForegroundColor Red
    exit 1
}

$conn = $DbConnections[$Target]

Write-Host "========================================" -ForegroundColor Cyan
Write-Host " EF migrate -> $Target"
Write-Host "========================================"

if ($Target -eq 'local') {
    $status = Join-Path $Root 'status-db.ps1'
    if (Test-Path $status) {
        & $status | Out-Null
    }
}

Push-Location (Join-Path $Root 'web')
try {
    Write-Host "dotnet ef database update ..."
    dotnet ef database update `
        --project ..\shared\AlRiwaf.Data.csproj `
        --context AppDbContext `
        --connection $conn
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}

if ($SeedAdzan) {
    Write-Host ""
    Write-Host "Seeding adzan_sounds (IsEnabled sample) ..." -ForegroundColor Yellow

    # Parse simple Host/Port/Database/Username/Password from connection string
    function Get-CsValue([string]$cs, [string]$key) {
        if ($cs -match "(?i)(?:^|;)\s*$([regex]::Escape($key))\s*=\s*([^;]+)") { return $Matches[1].Trim() }
        return $null
    }

    $hostName = Get-CsValue $conn 'Host'
    $port = Get-CsValue $conn 'Port'
    if (-not $port) { $port = '5432' }
    $dbName = Get-CsValue $conn 'Database'
    $user = Get-CsValue $conn 'Username'
    if (-not $user) { $user = Get-CsValue $conn 'User ID' }
    $pass = Get-CsValue $conn 'Password'

    $psqlCandidates = @(
        (Join-Path $Root 'tools\pgsql-client\extract\pgsql\bin\psql.exe'),
        (Join-Path $Root 'tools\pgsql\pgsql\bin\psql.exe'),
        'psql'
    )
    $psql = $psqlCandidates | Where-Object { $_ -eq 'psql' -or (Test-Path $_) } | Select-Object -First 1
    if (-not $psql) {
        Write-Host "WARN: psql tidak ditemukan — seed SQL dilewati. Restart web agar SeedAdzanSoundsAsync jalan." -ForegroundColor Yellow
    }
    else {
        $sqlFile = Join-Path $env:TEMP "alriwaf-seed-adzan-$Target.sql"
        @"
INSERT INTO adzan_sounds ("Nama", "SourcePath", "IsEnabled", "CreatedAt", "UpdatedAt")
SELECT 'Alarm Adzan Default', '/sounds/alarm_adzan.mp3', TRUE, NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM adzan_sounds);

INSERT INTO menus ("Judul", "Url", "Tipe", "Urutan", "Icon", "IsActive", "CreatedAt", "UpdatedAt")
SELECT 'Suara Adzan', '/Admin/AdzanSound', 'Admin',
       COALESCE((SELECT MAX("Urutan") FROM menus WHERE "Tipe" = 'Admin'), 0) + 1,
       'volume', TRUE, NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM menus WHERE "Url" = '/Admin/AdzanSound');

SELECT "Id", "Nama", "SourcePath", "IsEnabled" FROM adzan_sounds;
"@ | Set-Content -Path $sqlFile -Encoding UTF8

        if ($pass) { $env:PGPASSWORD = $pass }
        & $psql -h $hostName -p $port -U $user -d $dbName -f $sqlFile
        $env:PGPASSWORD = ''
        Remove-Item $sqlFile -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "OK: migrations applied to '$Target'." -ForegroundColor Green
