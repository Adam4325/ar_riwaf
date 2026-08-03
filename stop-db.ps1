# Stop PostgreSQL lokal AL-RIWAF
# Usage: .\stop-db.ps1
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\tools\pgsql\stop-postgres.ps1"
