using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Globalization;
[assembly:AssemblyTitle("Windows Update Pause")]
[assembly:AssemblyVersion("1.0.2.0")]
static class Engine {
    public static async Task<State> Read() {
        var data=await Run("status");
        var state=new JavaScriptSerializer().Deserialize<State>(data);
        if(state==null || state.Time==null) throw new Exception("无法读取计划任务。");
        return state;
    }
    public static Task<string> Run(string op,int days=35,int minutes=540,bool boot=true) {
        return Task.Run(async ()=>{
            string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsUpdatePause-"+Guid.NewGuid().ToString("N"));
            bool readOnly=op=="status"||op=="log";
            string command;
            if(!readOnly) Directory.CreateDirectory(dir);
            try {
                if(readOnly) {
                    using(var src=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Controller.ps1"))) {
                        var script="& {\n"+src.ReadToEnd()+"\n} "+op;
                        command="-EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                    }
                } else {
                foreach(var file in new[]{"Controller.ps1","Install.ps1","Undo.ps1","Refresh-Pause.ps1"}) {
                    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
                    using(var dest=File.Create(Path.Combine(dir,file))) stream.CopyTo(dest);
                }
                command=$"-File Controller.ps1 {op} {days} {minutes} {boot}";
                }
                var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                    $"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass {command}") {
                    WorkingDirectory=readOnly?Environment.SystemDirectory:dir, UseShellExecute=false, CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true,
                    StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
                };
                info.EnvironmentVariables["PSModulePath"]=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\Modules");
                using(var p=Process.Start(info)) {
                    var output=p.StandardOutput.ReadToEndAsync();
                    var error=p.StandardError.ReadToEndAsync();
                    if(!p.WaitForExit(90000)) {p.Kill();p.WaitForExit();throw new Exception("操作超时，请重新检查状态。");}
                    if(p.ExitCode!=0) throw new Exception((await error).Trim()+"\n"+(await output).Trim());
                    return (await output).Trim();
                }
            } finally { if(!readOnly) Directory.Delete(dir,true); }
        });
    }
}
