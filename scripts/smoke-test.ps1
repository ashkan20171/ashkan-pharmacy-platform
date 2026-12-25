param(
  [string]$WebUrl = 'http://localhost:3000',
  [string]$ApiUrl = 'http://localhost:5001'
)
$ErrorActionPreference = 'Stop'
$checks = @(
  @{ Name = 'Web application'; Url = "$WebUrl/"; Expected = 200 },
  @{ Name = 'API liveness'; Url = "$ApiUrl/health"; Expected = 200 },
  @{ Name = 'API readiness'; Url = "$ApiUrl/health/ready"; Expected = 200 }
)
$failed = 0
foreach ($check in $checks) {
  try {
    $response = Invoke-WebRequest -Uri $check.Url -Method Get -TimeoutSec 15 -SkipHttpErrorCheck
    if ([int]$response.StatusCode -eq $check.Expected) {
      Write-Host "PASS $($check.Name) ($($response.StatusCode))" -ForegroundColor Green
    } else {
      $failed++; Write-Host "FAIL $($check.Name): expected $($check.Expected), got $($response.StatusCode)" -ForegroundColor Red
    }
  } catch {
    $failed++; Write-Host "FAIL $($check.Name): $($_.Exception.Message)" -ForegroundColor Red
  }
}
if ($failed -gt 0) { throw "$failed smoke test(s) failed." }
Write-Host 'All smoke tests passed.' -ForegroundColor Green
