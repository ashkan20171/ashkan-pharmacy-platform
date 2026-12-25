param(
  [Parameter(Mandatory=$true)][string]$SaPassword,
  [string]$Container = '',
  [string]$Database = 'AshkanPharmacy',
  [string]$OutputDirectory = '.\backups'
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Container)) { $Container = (docker compose ps -q db | Select-Object -First 1) }
if ([string]::IsNullOrWhiteSpace($Container)) { throw 'SQL Server container was not found. Run docker compose up first or pass -Container.' }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$containerFile = "/var/opt/mssql/backup/$Database-$stamp.bak"
$hostFile = Join-Path $OutputDirectory "$Database-$stamp.bak"
docker exec $Container bash -lc 'mkdir -p /var/opt/mssql/backup'
if ($LASTEXITCODE -ne 0) { throw 'Could not create SQL Server backup directory.' }
$query = "BACKUP DATABASE [$Database] TO DISK=N'$containerFile' WITH COPY_ONLY, COMPRESSION, CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$containerFile' WITH CHECKSUM;"
docker exec $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $SaPassword -C -b -Q $query
if ($LASTEXITCODE -ne 0) { throw 'SQL Server backup or verification failed.' }
docker cp "${Container}:$containerFile" $hostFile
if ($LASTEXITCODE -ne 0) { throw 'Could not copy backup to host.' }
Write-Host "Verified backup created: $hostFile" -ForegroundColor Green
