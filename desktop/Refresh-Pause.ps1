#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$key = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
if (-not [Environment]::Is64BitProcess) { throw 'Run 64-bit Windows PowerShell as administrator.' }
$log = Join-Path $PSScriptRoot 'pause.log'
try {
    $days = 35
    $config = Join-Path $PSScriptRoot 'days.txt'
    if (Test-Path -LiteralPath $config) { $days = [int](Get-Content -LiteralPath $config -Raw) }
    if ($days -lt 1 -or $days -gt 35) { throw 'Invalid pause duration.' }
    $now = [DateTime]::UtcNow
    $start = $now.ToString("yyyy-MM-ddTHH:mm:ssZ",[Globalization.CultureInfo]::InvariantCulture)
    $end = $now.AddDays($days).ToString("yyyy-MM-ddTHH:mm:ssZ",[Globalization.CultureInfo]::InvariantCulture)
    $values = @{
        PauseUpdatesStartTime = $start
        PauseUpdatesExpiryTime = $end
        PauseFeatureUpdatesStartTime = $start
        PauseFeatureUpdatesEndTime = $end
        PauseQualityUpdatesStartTime = $start
        PauseQualityUpdatesEndTime = $end
    }
    # Open or create the key without replacing existing values or subkeys.
    $settingsKey = [Microsoft.Win32.Registry]::LocalMachine.CreateSubKey(($key -replace '^HKLM:\\', ''))
    if ($null -eq $settingsKey) { throw 'Cannot open Windows Update settings.' }
    $settingsKey.Dispose()
    foreach ($name in $values.Keys) {
        New-ItemProperty -Path $key -Name $name -PropertyType String -Value $values[$name] -Force | Out-Null
    }
    foreach ($name in $values.Keys) {
        if ((Get-ItemPropertyValue -Path $key -Name $name) -ne $values[$name]) {
            throw "Registry verification failed: $name"
        }
    }
    if ((Test-Path $log) -and (Get-Item $log).Length -gt 1MB) {
        Move-Item $log "$log.old" -Force
    }
    Add-Content $log "$start Registry dates written and read back; expiry=$end. Windows Update acceptance must be checked in Settings."
    Write-Host "Pause dates written through $end (UTC). Verify in Windows Update Settings."
} catch {
    Add-Content $log "$([DateTime]::UtcNow.ToString('o')) ERROR: $_"
    throw
}
