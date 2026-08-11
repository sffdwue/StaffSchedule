<#
.SYNOPSIS
    Stops the staff-schedule services started by start-backend.ps1.
#>
[CmdletBinding()]
param()

$names = @(
    'StaffSchedule.Employee.Api',
    'StaffSchedule.Schedule.Api',
    'StaffSchedule.Reporting.Api',
    'StaffSchedule.Gateway'
)

foreach ($name in $names) {
    $processes = Get-Process -Name $name -ErrorAction SilentlyContinue
    if ($processes) {
        $processes | Stop-Process -Force
        Write-Host "Stopped $name" -ForegroundColor Yellow
    }
}

Write-Host 'Done.' -ForegroundColor Green
