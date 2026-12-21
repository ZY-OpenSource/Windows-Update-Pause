#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:ProgramData 'LocalRollingUpdatePause'
$backup = Join-Path $root 'original-settings.clixml'
$taskName = 'Local-Rolling-Windows-Update-Pause'
$key = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
if (-not [Environment]::Is64BitProcess) { throw 'Run 64-bit Windows PowerShell as administrator.' }
$task = Get-ScheduledTask -TaskPath '\' -TaskName $taskName -ErrorAction SilentlyContinue
if ($task) {
    Disable-ScheduledTask -TaskPath '\' -TaskName $taskName | Out-Null
    Stop-ScheduledTask -TaskPath '\' -TaskName $taskName
    for ($i = 0; $i -lt 20; $i++) {
        if ((Get-ScheduledTask -TaskPath '\' -TaskName $taskName).State -ne 'Running') { break }
        Start-Sleep -Milliseconds 250
    }
    if ((Get-ScheduledTask -TaskPath '\' -TaskName $taskName).State -eq 'Running') { throw 'Worker is still running. Retry Undo.' }
    Unregister-ScheduledTask -TaskPath '\' -TaskName $taskName -Confirm:$false
}
if (-not (Test-Path $backup)) {
    if (Test-Path $root) { throw "Backup missing at $backup. Task removed; registry left untouched." }
    Write-Host 'Nothing installed; no changes needed.'
    return
}
$names = @('PauseUpdatesStartTime','PauseUpdatesExpiryTime','PauseFeatureUpdatesStartTime','PauseFeatureUpdatesEndTime','PauseQualityUpdatesStartTime','PauseQualityUpdatesEndTime')
$entries = Import-Clixml -LiteralPath $backup
if (@($entries).Count -ne 6 -or @(Compare-Object $names @($entries.Name)).Count) { throw 'Invalid backup.' }
# Open or create the key without replacing existing values or subkeys.
$settingsKey = [Microsoft.Win32.Registry]::LocalMachine.CreateSubKey(($key -replace '^HKLM:\\', ''))
if ($null -eq $settingsKey) { throw 'Cannot open Windows Update settings.' }
$settingsKey.Dispose()
foreach ($entry in $entries) {
    if ($entry.Exists) {
        New-ItemProperty -Path $key -Name $entry.Name -PropertyType $entry.Kind -Value $entry.Value -Force | Out-Null
    } else {
        $item = Get-Item -LiteralPath $key
        if ($item.GetValueNames() -contains $entry.Name) {
            Remove-ItemProperty -Path $key -Name $entry.Name
        }
    }
}
Remove-Item -LiteralPath $root -Recurse -Force
Write-Host 'Scheduled task removed. Original pause settings restored.'
Write-Host 'If the original settings were paused, use Resume updates in Settings when ready.'

