[CmdletBinding()]
param(
  [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]+\.sql$')][string]$OutputFile
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$infra = Join-Path $root 'backend/src/Ashkan.Pharmacy.Infrastructure/Ashkan.Pharmacy.Infrastructure.csproj'
$api = Join-Path $root 'backend/src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj'
$outDir = Join-Path $root 'artifacts/database'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$out = Join-Path $outDir $OutputFile
node (Join-Path $PSScriptRoot 'check-migrations.mjs')
if ($LASTEXITCODE -ne 0) { throw 'Migration source validation failed.' }
dotnet ef migrations script --idempotent --project $infra --startup-project $api --context PharmacyDbContext --output $out
if ($LASTEXITCODE -ne 0) { throw 'Idempotent SQL script generation failed.' }
Write-Host "Generated SQL for review: $out"
Write-Warning 'Do not apply this script until it has been reviewed and tested against a restored staging backup.'
