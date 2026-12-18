#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$taskName = 'Local-Rolling-Windows-Update-Pause'
$root = Join-Path $env:ProgramData 'LocalRollingUpdatePause'
$backup = Join-Path $root 'original-settings.clixml'
$key = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'
$names = @('PauseUpdatesStartTime','PauseUpdatesExpiryTime','PauseFeatureUpdatesStartTime','PauseFeatureUpdatesEndTime','PauseQualityUpdatesStartTime','PauseQualityUpdatesEndTime')
if (-not [Environment]::Is64BitProcess) { throw 'Run 64-bit Windows PowerShell as administrator.' }
foreach ($file in @('Refresh-Pause.ps1','Undo.ps1')) {
    if (-not (Test-Path (Join-Path $PSScriptRoot $file))) { throw "Missing file: $file. Extract the whole ZIP first." }
}
if ((Test-Path $root) -or (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue)) {
    throw "An installation or leftover folder already exists at $root. Run its Undo.ps1 first."
}
New-Item -ItemType Directory -Path $root | Out-Null
# SYSTEM runs the worker: only SYSTEM and Administrators may modify this directory.
$acl = New-Object System.Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true, $false)
foreach ($sidText in @('S-1-5-18','S-1-5-32-544')) {
    $sid = New-Object System.Security.Principal.SecurityIdentifier($sidText)
    $rule = New-Object System.Security.AccessControl.FileSystemAccessRule($sid, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow')
    $acl.AddAccessRule($rule)
}
Set-Acl -Path $root -AclObject $acl
$entries = foreach ($name in $names) {
    $item = Get-Item -LiteralPath $key -ErrorAction SilentlyContinue
    $exists = ($null -ne $item) -and ($item.GetValueNames() -contains $name)
    [pscustomobject]@{
        Name = $name
        Exists = $exists
        Value = $(if ($exists) { $item.GetValue($name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) } else { $null })
        Kind = $(if ($exists) { $item.GetValueKind($name).ToString() } else { 'String' })
    }
}
$entries | Export-Clixml -LiteralPath $backup
Copy-Item (Join-Path $PSScriptRoot 'Refresh-Pause.ps1') $root
Copy-Item (Join-Path $PSScriptRoot 'Undo.ps1') $root
try {
    $exe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $worker = Join-Path $root 'Refresh-Pause.ps1'
    $action = New-ScheduledTaskAction -Execute $exe -Argument ('-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}"' -f $worker)
    $triggers = @((New-ScheduledTaskTrigger -Daily -At '09:00'), (New-ScheduledTaskTrigger -AtStartup))
    $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 5)
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $triggers -Principal $principal -Settings $settings -Description 'Refresh Windows Update UX pause dates to now plus 35 days. Registry workaround; verify Windows acceptance.' | Out-Null
    & $worker
    Write-Host 'Installed: daily at 09:00, at startup, and after a missed schedule. No automatic restart.'
    Write-Host "Backup and log: $root"
    Start-Process 'ms-settings:windowsupdate'
} catch {
    Write-Warning "Installation failed. Run $root\Undo.ps1 to restore the original settings."
    throw
}
