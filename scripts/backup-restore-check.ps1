[CmdletBinding(SupportsShouldProcess=$true)]
param(
    [Parameter(Mandatory=$true)][string]$Server,
    [Parameter(Mandatory=$true)][string]$Username,
    [Parameter(Mandatory=$true)][string]$Password,
    [Parameter(Mandatory=$true)][ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })][string]$SourceBackup,
    [Parameter(Mandatory=$true)][string]$TestDatabase,
    [Parameter(Mandatory=$true)][string]$LogicalDataName,
    [Parameter(Mandatory=$true)][string]$LogicalLogName,
    [Parameter(Mandatory=$true)][string]$DataFilePath,
    [Parameter(Mandatory=$true)][string]$LogFilePath,
    [switch]$RestoreToDisposableDatabase
)
$ErrorActionPreference = 'Stop'

# This utility is intentionally limited to explicitly named test/QA databases.
if ($TestDatabase -notmatch '(?i)(^|[_-])(test|qa|sandbox)([_-]|$)' -or
    $TestDatabase -match '(?i)(production|prod|AshkanPharmacy$)') {
    throw "Refusing restore: target database name must clearly identify a TEST/QA/SANDBOX database."
}
if ([IO.Path]::GetExtension($SourceBackup) -ne '.bak') {
    throw 'SourceBackup must be a SQL Server .bak file.'
}
foreach ($path in @($DataFilePath, $LogFilePath)) {
    if ([IO.Path]::GetFileNameWithoutExtension($path) -notmatch [regex]::Escape($TestDatabase)) {
        throw "Data/log file names must include the target test database name: $TestDatabase"
    }
}
# DataFilePath and LogFilePath are interpreted by SQL Server, not by this PowerShell host.
# Ensure their parent directories exist and are writable by the SQL Server service account.

$backup = (Resolve-Path -LiteralPath $SourceBackup).Path.Replace("'", "''")
$db = $TestDatabase.Replace(']', ']]')
$dataLogical = $LogicalDataName.Replace("'", "''")
$logLogical = $LogicalLogName.Replace("'", "''")
$dataPath = $DataFilePath.Replace("'", "''")
$logPath = $LogFilePath.Replace("'", "''")
$connectionArgs = @('-S', $Server, '-U', $Username, '-C', '-b', '-r', '1')
$previousSqlcmdPassword = $env:SQLCMDPASSWORD
$env:SQLCMDPASSWORD = $Password
try {
    $verifySql = "RESTORE VERIFYONLY FROM DISK=N'$backup' WITH CHECKSUM;"
    & sqlcmd @connectionArgs -Q $verifySql
    if ($LASTEXITCODE -ne 0) { throw 'RESTORE VERIFYONLY failed. No database was changed.' }
    Write-Host 'Backup verification succeeded.' -ForegroundColor Green

    if (-not $RestoreToDisposableDatabase) {
        Write-Host 'Verification-only mode. No database was restored or overwritten.' -ForegroundColor Yellow
        return
    }

$restoreSql = @"
IF DB_ID(N'$db') IS NOT NULL
BEGIN
    ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END;
RESTORE DATABASE [$db]
FROM DISK=N'$backup'
WITH MOVE N'$dataLogical' TO N'$dataPath',
     MOVE N'$logLogical' TO N'$logPath',
     REPLACE, CHECKSUM, RECOVERY;
ALTER DATABASE [$db] SET MULTI_USER;
"@
    if ($PSCmdlet.ShouldProcess($TestDatabase, 'Restore backup into disposable TEST database')) {
        & sqlcmd @connectionArgs -Q $restoreSql
        if ($LASTEXITCODE -ne 0) { throw 'Restore into the disposable test database failed.' }
        Write-Host "Restore completed into $TestDatabase. Validate the restored application before discarding it." -ForegroundColor Green
    }
}
finally {
    if ($null -eq $previousSqlcmdPassword) { Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue }
    else { $env:SQLCMDPASSWORD = $previousSqlcmdPassword }
}
