param([string]$op,[int]$days,[int]$minutes,[string]$atBoot)
$boot=($atBoot -eq "True")
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$taskName='Local-Rolling-Windows-Update-Pause'
$root=Join-Path ([Environment]::GetFolderPath('CommonApplicationData')) 'LocalRollingUpdatePause'
$env:ProgramData=Split-Path $root
$worker=Join-Path $root 'Refresh-Pause.ps1'
$backup=Join-Path $root 'original-settings.clixml'
$config=Join-Path $root 'days.txt'
$exe=Join-Path ([Environment]::SystemDirectory) 'WindowsPowerShell\v1.0\powershell.exe'
$argLine='-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}"' -f $worker
function Assert-Root {
    $folder=Get-Item -LiteralPath $root -Force
    $acl=Get-Acl -LiteralPath $root
    if (!$acl.AreAccessRulesProtected -or !$folder.PSIsContainer -or ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected installation directory.' }
    $allowed='S-1-5-18','S-1-5-32-544'
    if ($acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -notin $allowed) { throw 'Unexpected folder owner.' }
    foreach ($rule in $acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])) {
        if ($rule.IdentityReference.Value -notin $allowed) { throw 'Unexpected folder permissions.' }
    }
    foreach ($file in Get-ChildItem -LiteralPath $root -Force) {
        if ($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $file.Name -notin @('Refresh-Pause.ps1','Undo.ps1','pause.log','pause.log.old','days.txt','original-settings.clixml')) { throw 'Unexpected installation contents.' }
    }
}
function Set-PauseTask {
    if ($days -lt 1 -or $days -gt 35) { throw 'Invalid days' }
    $action=New-ScheduledTaskAction -Execute $exe -Argument $argLine
    $triggers=@(New-ScheduledTaskTrigger -Daily -At ([datetime]::Today.AddMinutes($minutes)))
    if ($boot) { $triggers+=New-ScheduledTaskTrigger -AtStartup }
    $principal=New-ScheduledTaskPrincipal -UserId SYSTEM -LogonType ServiceAccount -RunLevel Highest
    $settings=New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 5)
    Set-Content -LiteralPath $config -Value $days -Encoding Ascii
    Register-ScheduledTask -TaskName $taskName -TaskPath '\' -Action $action -Trigger $triggers -Principal $principal -Settings $settings -Force -Description 'Windows Update Pause' | Out-Null
}
try {
    Import-Module (Join-Path ([Environment]::SystemDirectory) 'WindowsPowerShell\v1.0\Modules\ScheduledTasks\ScheduledTasks.psd1')
    $task=Get-ScheduledTask -TaskPath '\' | Where-Object TaskName -eq $taskName
    $installed=Test-Path -LiteralPath $root
    if ($installed) { Assert-Root }
    if ($task -and ($task.Actions.Count -ne 1 -or $task.Actions[0].Execute -ne $exe -or $task.Actions[0].Arguments -ne $argLine)) { throw 'Task name conflict.' }
    if ($op -eq 'status') {
        $info=if ($task) { $task | Get-ScheduledTaskInfo }
        $daily=$task.Triggers | Where-Object { $_.CimClass.CimClassName -eq 'MSFT_TaskDailyTrigger' } | Select-Object -First 1
        $startup=$task.Triggers | Where-Object { $_.CimClass.CimClassName -eq 'MSFT_TaskBootTrigger' }
        $expiry=Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name PauseUpdatesExpiryTime -ErrorAction SilentlyContinue
        function Stamp($t) { if ($t -and $t.Year -gt 2000) { $t.ToString('s',[Globalization.CultureInfo]::InvariantCulture) } }
        $state=[ordered]@{
            Installed=[bool]($installed -or $task)
            Ready=[bool]($task -and $task.State -in 'Ready','Running' -and $daily.Enabled -and (Test-Path $worker) -and (Test-Path $backup) -and ($info.LastTaskResult -in 0,267011,267009))
            Expiry=[string]$expiry; Last=(Stamp $info.LastRunTime); Next=(Stamp $info.NextRunTime)
            Days=$(if (Test-Path $config) { [int](Get-Content $config -Raw) } else {35})
            Time=$(if ($daily) { $daily.StartBoundary.Substring(11,5) } else {'09:00'})
            Boot=[bool]($startup -or !$task); Result=[string]$info.LastTaskResult
        }
        [Console]::WriteLine(($state | ConvertTo-Json -Compress))
    } elseif ($op -eq 'log') {
        $log=Join-Path $root 'pause.log'
        if (Test-Path $log) { Get-Content $log -Tail 150 | ForEach-Object { [Console]::WriteLine($_) } }
    } elseif ($op -eq 'undo') {
        & "$PSScriptRoot\Undo.ps1"
    } elseif ($op -eq 'install') {
        & "$PSScriptRoot\Install.ps1"
    } elseif ($op -in 'save','refresh') {
        if (!(Test-Path $backup)) { throw 'Missing original backup.' }
        if ($task.State -eq 'Running') { throw 'Task is running. Retry later.' }
        if ($op -eq 'save') {
            Copy-Item "$PSScriptRoot\Refresh-Pause.ps1" $worker -Force
            Set-PauseTask
        }
        & $worker
    } else { throw 'Invalid operation.' }
} catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }
