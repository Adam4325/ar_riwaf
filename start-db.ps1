# Start PostgreSQL lokal AL-RIWAF (port 5432)
# Usage: .\start-db.ps1
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\tools\pgsql\start-postgres.ps1"
