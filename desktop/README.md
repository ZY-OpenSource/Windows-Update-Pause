# Windows Update Pause · 桌面测试版 1.0.2

适用 Windows 10 / 11 x64，依赖 .NET Framework 4.8 或更高的 4.x 版、Windows PowerShell 5.1 和任务计划程序。程序未签名，首次运行可能提示未知发布者。请只在有管理权限且允许调整更新策略的设备上使用。暂停会延迟安全补丁，不能取消已安排的重启。请留出维护时间安装更新。

## 使用与验证

1. 只需复制 WindowsUpdatePause.exe 到 Windows，双击，确认管理员权限。启动只读状态。若检测到兼容的旧版计划任务，会显示已有状态，请先核对原有设置。
2. 干净环境首次运行默认关闭。可在设置中选择 1–35 天、每日刷新时间和是否开机刷新。未开启时修改仅在本次运行有效。已开启时保存会重建计划任务并立即刷新。只调整托盘选项不会修改暂停日期或计划任务。

3. 打开主开关并确认，默认开机和每天 09:00 刷新至 35 天后。点击「打开系统更新」，核实页面确实显示已暂停及日期。主界面依据注册表和任务状态推断，系统可能不接受写入。若不一致请撤销。
4. 「立即刷新」执行一次写入和回读，日志记录 UTC 时间。上次自动刷新显示任务计划程序的运行时间，首次自动执行前可能为空。退出 EXE 后仍会按计划执行。次日检查系统更新页日期是否顺延。
5. 关闭开关并确认会删除任务，按原始备份恢复六个日期值，覆盖后续的手动调整，清除工具备份和日志。如果原先已经暂停，请在系统更新页按需继续更新。直接删除 EXE 不会撤销任务。
6. 如果程序无法打开，可检查 %ProgramData%\LocalRollingUpdatePause 下的备份和 Undo.ps1，确认来自本工具后用管理员 Windows PowerShell 运行该撤销脚本。请勿手动删除备份目录。

## 系统托盘

默认点击 × 隐藏到系统托盘。双击盾牌图标或右键选择「打开主界面」可恢复。右键选择「彻底退出」结束桌面程序，已启用的计划任务继续执行。托盘图标可能在任务栏的隐藏图标区。设置中可取消本次运行的托盘选项，下一次启动恢复默认。

## 构建

本目录中的 ps1 是桌面版嵌入资源，勿单独运行 Install.ps1。Windows 安装 VS Build Tools 的 Roslyn 编译器和 .NET Framework 4.8 Developer Pack，在开发者命令提示符中运行

    csc -noconfig -lib:"%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8" @compile.rsp

跨平台可用 sh build.sh <工具目录>，该目录需含 sdk/ 下的 .NET SDK 8.0.428 和解压至根目录的 Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3。python3 verify.py 检查本次构建的二进制及嵌入资源。StateTests.cs 与 State.cs 单独编译为控制台程序运行。
