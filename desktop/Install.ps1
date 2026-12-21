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

# SYSTEM runs the worker: only SYSTEM and Administrators may modify this directory.
$acl = New-Object System.Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true, $false)
foreach ($sidText in @('S-1-5-18','S-1-5-32-544')) {
    $sid = New-Object System.Security.Principal.SecurityIdentifier($sidText)
    $rule = New-Object System.Security.AccessControl.FileSystemAccessRule($sid, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow')
    $acl.AddAccessRule($rule)
}
[IO.Directory]::CreateDirectory($root,$acl) | Out-Null
Assert-Root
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
    Set-PauseTask
    & $worker

    Write-Host "Backup and log: $root"

} catch {
    Write-Warning "Installation failed. Run $root\Undo.ps1 to restore the original settings."
    throw
}
