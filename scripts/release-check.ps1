$ErrorActionPreference = "Stop"
Write-Host "== Ashkan Pharmacy Release Gate ==" -ForegroundColor Cyan

Write-Host "`n[1/3] Frontend security tests"
npm run test:release
if ($LASTEXITCODE -ne 0) { throw "Frontend tests failed." }

Write-Host "`n[2/3] Backend restore/build"
dotnet restore backend/Ashkan.Pharmacy.sln
if ($LASTEXITCODE -ne 0) { throw "Backend restore failed." }
dotnet build backend/Ashkan.Pharmacy.sln --no-restore --configuration Release
if ($LASTEXITCODE -ne 0) { throw "Backend build failed." }

Write-Host "`n[3/3] Docker Compose validation"
docker compose config --quiet
if ($LASTEXITCODE -ne 0) { throw "Docker Compose validation failed." }

Write-Host "`nRelease checks completed successfully." -ForegroundColor Green
