<#
.SYNOPSIS
    Starts the three microservices and the API gateway, each in its own window.

.DESCRIPTION
    Order matters on a cold start: the Schedule service seeds the sample week by
    calling the Employee service, so the Employee service goes up first.

.EXAMPLE
    .\start-backend.ps1
#>
[CmdletBinding()]
param(
    [switch]$SameWindow
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$services = @(
    @{ Name = 'Employee  (5101)'; Path = 'src\services\Employee\StaffSchedule.Employee.Api' },
    @{ Name = 'Schedule  (5102)'; Path = 'src\services\Schedule\StaffSchedule.Schedule.Api' },
    @{ Name = 'Reporting (5103)'; Path = 'src\services\Reporting\StaffSchedule.Reporting.Api' },
    @{ Name = 'Gateway   (5000)'; Path = 'src\gateway\StaffSchedule.Gateway' }
)

foreach ($service in $services) {
    $full = Join-Path $root $service.Path
    Write-Host "Starting $($service.Name)..." -ForegroundColor Cyan

    if ($SameWindow) {
        Start-Process -FilePath 'dotnet' -ArgumentList 'run' -WorkingDirectory $full -NoNewWindow
    }
    else {
        Start-Process -FilePath 'powershell' `
            -ArgumentList '-NoExit', '-Command', "Set-Location '$full'; dotnet run"
    }

    # The Employee service must be listening before the Schedule service seeds against it.
    Start-Sleep -Seconds 4
}

$ip = (Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.PrefixOrigin -eq 'Dhcp' -and $_.IPAddress -notlike '169.254.*' } |
    Select-Object -First 1).IPAddress

Write-Host ''
Write-Host 'All services starting. Once they are up:' -ForegroundColor Green
Write-Host '  App        http://localhost:5000        (gateway serves the UI and the API)'
if ($ip) {
    Write-Host "  On a phone http://${ip}:5000" -ForegroundColor Yellow
}
Write-Host '  Employee   http://localhost:5101/swagger'
Write-Host '  Schedule   http://localhost:5102/swagger'
Write-Host '  Reporting  http://localhost:5103/swagger'
Write-Host ''
Write-Host 'The UI on port 5000 is whatever publish-web.ps1 last built.' -ForegroundColor DarkGray
Write-Host 'For live reload while developing instead:  cd web; npm start  (http://localhost:4200)' -ForegroundColor DarkGray
