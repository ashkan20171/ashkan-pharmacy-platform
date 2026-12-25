[CmdletBinding()]
param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (-not (Test-Path -LiteralPath '.env.production' -PathType Leaf)) {
        throw 'Missing .env.production. Copy .env.production.example and set unique secrets.'
    }
    foreach ($cert in @('deploy/nginx/certs/fullchain.pem','deploy/nginx/certs/privkey.pem')) {
        if (-not (Test-Path -LiteralPath $cert -PathType Leaf)) {
            throw "Missing TLS file: $cert"
        }
    }

    Write-Host '== Ashkan Pharmacy Production Preflight ==' -ForegroundColor Cyan
    $env:NODE_ENV = 'production'
    npm run check:production-env
    if ($LASTEXITCODE -ne 0) { throw 'Production environment validation failed.' }

    docker compose -f docker-compose.production.yml --env-file .env.production config --quiet
    if ($LASTEXITCODE -ne 0) { throw 'Production Docker Compose configuration is invalid.' }

    if ($SkipBuild) {
        docker compose -f docker-compose.production.yml --env-file .env.production up -d
    } else {
        docker compose -f docker-compose.production.yml --env-file .env.production up -d --build
    }
    if ($LASTEXITCODE -ne 0) { throw 'Docker Compose deployment failed.' }

    Write-Host 'Deployment command completed. Verify HTTPS health and container logs before opening traffic.' -ForegroundColor Green
}
finally {
    Remove-Item Env:NODE_ENV -ErrorAction SilentlyContinue
    Pop-Location
}
