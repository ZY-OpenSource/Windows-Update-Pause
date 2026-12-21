using System;
class StateTests {
    static void Main(){
        var s=new State{Expiry=DateTime.UtcNow.AddDays(35).ToString("o")};
        if(s.Healthy)throw new Exception("no installation");
        s.Installed=true;
        if(s.Healthy)throw new Exception("task not ready");
        s.Ready=true;
        if(!s.Healthy)throw new Exception("active");
        foreach(string v in new[]{null,"","invalid",DateTime.UtcNow.AddDays(-1).ToString("o")}){
            s.Expiry=v;if(s.Healthy)throw new Exception("expiry");
        }
        if(!TrayPolicy.DefaultEnabled)throw new Exception("tray default");
        foreach(bool active in new[]{false,true}) {
            if(TrayPolicy.OnClose(true,false,active)!=CloseMode.Hide)throw new Exception("hide");
            var expected=active?CloseMode.Wait:CloseMode.Exit;
            if(TrayPolicy.OnClose(true,true,active)!=expected)throw new Exception("exit");
            if(TrayPolicy.OnClose(false,false,active)!=expected)throw new Exception("opt out");
        }
        Console.WriteLine("7 state and 7 tray tests OK");
    }
}
