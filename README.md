# Windows Update Pause

**[下载桌面测试版 v1.0.2 · Windows x64](https://github.com/ZY-OpenSource/Windows-Update-Pause/releases/tag/v1.0.2)** · [桌面版使用说明和源码](desktop/) · [English instructions](#english)

解压后运行 `WindowsUpdatePause.exe`。支持 Windows 10 / 11 x64，需要 .NET Framework 4.8、Windows PowerShell 5.1 和管理员权限。程序未签名。**暂停更新也会推迟安全补丁。**

- 已装脚本版可先直接打开桌面版查看任务状态，无需先撤销。升级桌面版时请先退出旧程序，再替换 EXE。
- 点击 × 收到系统托盘，双击盾牌恢复窗口。右键选择「彻底退出」仅退出桌面程序，计划任务仍会运行。
- 如需撤销自动暂停，请在主界面关闭开关并确认。操作会恢复备份中的暂停日期，覆盖之后的手动调整。

**Desktop preview** · [Download v1.0.2](https://github.com/ZY-OpenSource/Windows-Update-Pause/releases/tag/v1.0.2). Extract and run the unsigned EXE as administrator on Windows 10/11 x64 with .NET Framework 4.8 and Windows PowerShell 5.1. The UI is in Chinese. Close hides the window in the tray. Double-click to restore. Exiting the app leaves the scheduled task enabled. Pausing updates delays security fixes.

## PowerShell 脚本版

A reversible PowerShell utility that refreshes Windows Update pause dates at startup and daily. [English instructions](#english)

用 Windows PowerShell 将系统更新暂停日期设为运行当天的 35 天后。工具在安装时执行一次，此后由计划任务在开机和每天 09:00 刷新，错过计划会尝试补跑。脚本不会禁用更新服务、唤醒电脑或主动重启。

> **暂停也会推迟安全补丁。** 请安排维护时间，撤销后及时更新。公司管理的设备请先确认 IT 允许。工具不会取消已安排的重启。

## 安装

1. 在 GitHub 选择 **Code → Download ZIP**，完整解压。先检查三个脚本，计划任务会以 SYSTEM 权限执行。
2. 以管理员身份打开 **64 位 Windows PowerShell 5.1**，用下方命令进入解压后包含三个脚本的目录，替换示例路径。

```powershell
Set-Location -LiteralPath "D:\Tools\Windows-Update-Pause-main"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1
```

3. 查看自动打开的「设置 → Windows 更新」。如果页面没有刷新，关闭设置后重新打开。确认显示「更新已暂停」和约 35 天后的日期。
4. 次日 09:00 后再次打开页面，检查日期是否顺延一天。如果没有生效，查看下方日志并撤销。

**旧版迁移**　若已安装同名任务，先在新解压目录运行下方新版撤销命令，再安装。请保留原备份。旧版如已清除未备份的其他设置，本工具无法恢复。

## 撤销

在解压目录的管理员 PowerShell 中运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Undo.ps1
```

若已删除本版下载文件，可使用安装副本：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$env:ProgramData\LocalRollingUpdatePause\Undo.ps1"
```

撤销会移除计划任务，按安装前备份还原六个日期值，覆盖后续手动调整，并删除工具目录、备份和日志。备份缺失时脚本不会改动注册表。若仍显示暂停，请点「继续更新」。只点「继续更新」会保留计划任务，下次运行会再次尝试暂停。

## 工作方式与排查

- [Install.ps1](Install.ps1) 备份六个日期值到 `%ProgramData%\LocalRollingUpdatePause\original-settings.clixml`，复制脚本并注册任务。
- [Refresh-Pause.ps1](Refresh-Pause.ps1) 在 `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` 写入总体更新、功能更新和质量更新的起止时间，并回读核对。
- [Undo.ps1](Undo.ps1) 停止并删除任务，恢复原值。不要将其他文件放入工具安装目录，撤销时会删除整个目录。

在管理员 PowerShell 中查看任务与日志：

```powershell
Get-ScheduledTask -TaskName 'Local-Rolling-Windows-Update-Pause'
Get-ScheduledTaskInfo -TaskName 'Local-Rolling-Windows-Update-Pause'
Get-Content "$env:ProgramData\LocalRollingUpdatePause\pause.log" -Tail 10
```

首次刷新由安装脚本直接执行。任务返回 0 和日志回读成功仅说明脚本运行结果。此方法依赖系统内部注册表设置，Windows 版本或策略可能影响效果。长期关机跨过到期日后，系统可能先于任务启动更新。

已在一台 Windows 电脑上确认旧版撤销和首次安装后的暂停日期。跨日自动延期和其他系统版本仍待验证。反馈问题时请附系统版本、预期和实际日期，并遮盖用户名、设备名等个人信息。

## English

Use an elevated 64-bit Windows PowerShell 5.1 console. Download and extract the repository, review the scripts and change to their directory. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1`. This registers a SYSTEM task that attempts to set a 35-day pause at startup and daily at 09:00 local time. Reopen Windows Update settings to verify the date, then check again the next day.

Pausing delays security fixes. Schedule time for updates. This registry workaround may fail on some builds or managed devices. To remove the task and restore the six backed-up values, run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Undo.ps1` from the extracted folder. This deletes the tool's installation directory and logs. Resume updates in Settings if needed.

## Development

Run `powershell.exe -NoProfile -File .\tests\Check.ps1` for static checks without installing the task. For runtime testing, use a disposable Windows VM and verify unrelated registry values survive installation, refresh and removal.

[MIT License](LICENSE) © 2026 Windows Update Pause contributors
