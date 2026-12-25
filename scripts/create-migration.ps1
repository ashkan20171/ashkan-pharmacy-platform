[CmdletBinding()]
param(
  [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z][A-Za-z0-9_]{2,60}$')][string]$Name
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$infra = Join-Path $root 'backend/src/Ashkan.Pharmacy.Infrastructure/Ashkan.Pharmacy.Infrastructure.csproj'
$api = Join-Path $root 'backend/src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw ' .NET 10 SDK is required.' }
if (-not (Test-Path $infra) -or -not (Test-Path $api)) { throw 'Expected Infrastructure/API projects were not found.' }
Write-Host 'Creating migration source only; this does not connect to or modify a database.'
dotnet ef migrations add $Name --project $infra --startup-project $api --context PharmacyDbContext --output-dir Migrations
if ($LASTEXITCODE -ne 0) { throw 'EF Core migration generation failed.' }
node (Join-Path $PSScriptRoot 'check-migrations.mjs')
if ($LASTEXITCODE -ne 0) { throw 'Generated migration failed source validation.' }
