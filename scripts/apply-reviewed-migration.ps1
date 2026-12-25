[CmdletBinding(SupportsShouldProcess=$true, ConfirmImpact='High')]
param(
  [Parameter(Mandatory=$true)][ValidateSet('Staging','Production')][string]$Environment,
  [Parameter(Mandatory=$true)][string]$SqlFile,
  [Parameter(Mandatory=$true)][string]$BackupEvidence,
  [switch]$Execute
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sqlPath = (Resolve-Path $SqlFile).Path
$backupPath = (Resolve-Path $BackupEvidence).Path
if ([IO.Path]::GetExtension($sqlPath) -ne '.sql') { throw 'Migration input must be a reviewed .sql file.' }
if ((Get-Item $sqlPath).Length -lt 100) { throw 'SQL file is unexpectedly small; refusing to continue.' }
if ((Get-Item $backupPath).Length -lt 1) { throw 'Backup evidence file is empty.' }
if (-not $Execute) { Write-Host "PREVIEW ONLY: $Environment migration SQL: $sqlPath"; Write-Host "Backup evidence: $backupPath"; Write-Host 'Re-run with -Execute after peer/DBA approval.'; exit 0 }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd is required to apply reviewed SQL.' }
if (-not $PSCmdlet.ShouldProcess("$Environment SQL database", "Apply reviewed migration $sqlPath")) { exit 0 }
# sqlcmd reads credentials from SQLCMDPASSWORD; never place passwords on the command line.
if ([string]::IsNullOrWhiteSpace($env:SQLCMDPASSWORD) -or [string]::IsNullOrWhiteSpace($env:ASHKAN_SQL_SERVER) -or [string]::IsNullOrWhiteSpace($env:ASHKAN_SQL_DATABASE) -or [string]::IsNullOrWhiteSpace($env:ASHKAN_SQL_USER)) {
  throw 'Set SQLCMDPASSWORD, ASHKAN_SQL_SERVER, ASHKAN_SQL_DATABASE and ASHKAN_SQL_USER in the secure deployment environment.'
}
Write-Warning "Applying reviewed SQL to $Environment / $($env:ASHKAN_SQL_SERVER) / $($env:ASHKAN_SQL_DATABASE)."
sqlcmd -S $env:ASHKAN_SQL_SERVER -d $env:ASHKAN_SQL_DATABASE -U $env:ASHKAN_SQL_USER -b -V 16 -i $sqlPath
if ($LASTEXITCODE -ne 0) { throw 'sqlcmd failed. Stop rollout, preserve logs, and follow the approved recovery plan.' }
Write-Host 'SQL script completed. Verify __EFMigrationsHistory, application smoke tests and business-critical workflows before deploying API instances.'
