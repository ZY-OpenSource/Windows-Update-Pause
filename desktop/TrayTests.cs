using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using Forms = System.Windows.Forms;

// Compile instead of Engine.cs. No system changes or PowerShell calls.
static class Engine {
    public static Task<State> Read() => Task.FromResult(new State());
    public static Task<string> Run(string op, int days=35, int minutes=540, bool boot=true) {
        throw new InvalidOperationException(op);
    }
}

static class TrayTests {
    [STAThread] static void Main() {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var window = (Window)Activator.CreateInstance(typeof(App), true);
        var tray = (Forms.NotifyIcon)typeof(App).GetField("tray",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
        bool closed = false;
        window.Closed += (s,e) => closed = true;
        window.Show();
        window.Close();
        if (closed || window.IsVisible || !tray.Visible) throw new Exception("Hide failed");
        var menu = tray.ContextMenuStrip.Items;
        menu[0].PerformClick();
        if (!window.IsVisible) throw new Exception("Restore failed");
        window.Close();
        menu[menu.Count-1].PerformClick();
        if (!closed || tray.Visible) throw new Exception("Exit failed");
        application.Shutdown();
        Console.WriteLine("Tray hide, restore and exit passed");
    }
}
