using System;
using System.Globalization;
public class State {
    public bool Installed, Ready, Boot;
    public string Expiry, Last, Next, Time, Result;
    public int Days;
    public static DateTime Date(string s) {
        DateTime t;
        return DateTime.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal,out t)?t:DateTime.MinValue;
    }
    public bool Healthy => Installed && Ready && Date(Expiry)>DateTime.Now;
}

enum CloseMode { Hide, Wait, Exit }
static class TrayPolicy {
    internal const bool DefaultEnabled=true;
    internal static CloseMode OnClose(bool trayEnabled,bool explicitExit,bool busy) {
        if(trayEnabled && !explicitExit)return CloseMode.Hide;
        return busy ? CloseMode.Wait : CloseMode.Exit;
    }
}
