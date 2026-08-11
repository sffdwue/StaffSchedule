<#
.SYNOPSIS
    Builds the Angular app and drops it into the gateway's wwwroot.

.DESCRIPTION
    After this runs, the gateway serves the UI and the API from the same origin
    (http://<your-ip>:5000), which is what lets a phone on the same Wi-Fi use the app
    without any CORS or second-port setup.

    Re-run this whenever you change anything under web/.

.EXAMPLE
    .\publish-web.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$webDir = Join-Path $root 'web'
$wwwroot = Join-Path $root 'src\gateway\StaffSchedule.Gateway\wwwroot'

Write-Host 'Building the Angular app for production...' -ForegroundColor Cyan
Push-Location $webDir
try {
    & npx ng build --configuration production
    if ($LASTEXITCODE -ne 0) { throw "ng build failed with exit code $LASTEXITCODE." }
}
finally {
    Pop-Location
}

# Angular's application builder emits into dist/<project>/browser.
$distDir = Join-Path $webDir 'dist\staff-schedule-web\browser'
if (-not (Test-Path $distDir)) {
    throw "Expected build output at $distDir but it was not found."
}

Write-Host 'Copying the build into the gateway...' -ForegroundColor Cyan
if (Test-Path $wwwroot) {
    Remove-Item -Path $wwwroot -Recurse -Force
}
New-Item -ItemType Directory -Path $wwwroot -Force | Out-Null
Copy-Item -Path (Join-Path $distDir '*') -Destination $wwwroot -Recurse -Force

$ip = (Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.PrefixOrigin -eq 'Dhcp' -and $_.IPAddress -notlike '169.254.*' } |
    Select-Object -First 1).IPAddress

Write-Host ''
Write-Host 'Done. Restart the gateway, then open:' -ForegroundColor Green
Write-Host "  On this PC   http://localhost:5000"
if ($ip) {
    Write-Host "  On your phone http://${ip}:5000" -ForegroundColor Yellow
}
Write-Host ''
Write-Host 'If the phone cannot connect, the Windows Firewall still needs to allow port 5000.' -ForegroundColor DarkYellow
Write-Host 'See the "Access it from a phone" section of README.md for the exact command.' -ForegroundColor DarkYellow
