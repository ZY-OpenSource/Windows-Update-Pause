using System;
using System.Globalization;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Shell;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

class App : Window {
    const string Blue="#0067c0", Ink="#192432", Grey="#536071", Green="#009542";
    static Color C(string s)=>(Color)ColorConverter.ConvertFromString(s);
    static Brush B(string s)=>new SolidColorBrush(C(s));
    static LinearGradientBrush Gradient(string a,string b)=>new LinearGradientBrush(C(a),C(b),75);
    static TextBlock T(string s,double size=15,string color=Ink,bool bold=false)=>new TextBlock{
        Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=V.Center};
    static TextBlock Glyph(string code,string color=Grey,double size=19) {
        var t=T(code,size,color); t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
    }
    static StackPanel Line(params UIElement[] items) {
        var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=V.Center};
        foreach(var x in items)p.Children.Add(x);return p;
    }
    static Grid Pair(FrameworkElement l,FrameworkElement r) {
        var grid=new Grid();l.HorizontalAlignment=H.Left;r.HorizontalAlignment=H.Right;
        grid.Children.Add(l);grid.Children.Add(r);return grid;
    }
    static Border Card(UIElement child)=>new Border{Child=child,Background=B("#faffffff"),CornerRadius=new CornerRadius(9),
        BorderBrush=B("#d6e0eb"),BorderThickness=new Thickness(1),Padding=new Thickness(16,0,16,0),Margin=new Thickness(0,0,0,12)};
    static Button ButtonFor(object content,Action click,bool primary=false,bool flat=false) {
        var b=new Button{Content=content,Height=flat?34:43,Background=flat?Brushes.Transparent:B(primary?Blue:"#ffffff"),
            BorderBrush=B("#cbd5df"),BorderThickness=new Thickness(flat||primary?0:1),Cursor=Cursors.Hand,Padding=new Thickness(8,0,8,0)};
        var edge=new FrameworkElementFactory(typeof(Border));
        edge.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));
        edge.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        edge.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
        edge.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
        edge.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,H.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        edge.AppendChild(presenter);b.Template=new ControlTemplate(typeof(Button)){VisualTree=edge};
        var bg=b.Background;
        b.MouseEnter+=(s,e)=>b.Background=B(primary?"#07569f":"#e4effa");
        b.MouseLeave+=(s,e)=>b.Background=bg;
        b.Click+=(s,e)=>click();return b;
    }
    // GitHub mark from primer/octicons, icons/mark-github-16.svg (MIT).
    const string GitHubMark="M 6.766 11.328 c -2.063 -.25 -3.516 -1.734 -3.516 -3.656 0 -.781 .281 -1.625 .75 -2.188 -.203 -.515 -.172 -1.609 .063 -2.062 .625 -.078 1.468 .25 1.968 .703 .594 -.187 1.219 -.281 1.985 -.281 .765 0 1.39 .094 1.953 .265 .484 -.437 1.344 -.765 1.969 -.687 .218 .422 .25 1.515 .046 2.047 .5 .593 .766 1.39 .766 2.203 0 1.922 -1.453 3.375 -3.547 3.64 .531 .344 .89 1.094 .89 1.954 v 1.625 c 0 .468 .391 .734 .86 .547 C 13.781 14.359 16 11.53 16 8.03 16 3.61 12.406 0 7.984 0 3.563 0 0 3.61 0 8.031 a 7.88 7.88 0 0 0 5.172 7.422 c .422 .156 .828 -.125 .828 -.547 v -1.25 c -.219 .094 -.5 .156 -.75 .156 -1.031 0 -1.64 -.562 -2.078 -1.609 -.172 -.422 -.36 -.672 -.719 -.719 -.187 -.015 -.25 -.093 -.25 -.187 0 -.188 .313 -.328 .625 -.328 .453 0 .844 .281 1.25 .86 .313 .452 .64 .655 1.031 .655 s .641 -.14 1 -.5 c .266 -.265 .47 -.5 .657 -.656 Z";
    const string LogPage="M3 0.75 H9 L14 5.75 V14 Q14 15.25 12.75 15.25 H3.25 Q2 15.25 2 14 V2 Q2 0.75 3 0.75 Z M9 1 V5.75 H13.75 M4.75 7.5 H11.25 M4.75 10 H11.25 M4.75 12.5 H9";
    static Button FooterLink(string path,string label,Action click,bool outline=false) {
        var icon=new System.Windows.Shapes.Path{
            Data=Geometry.Parse(path),Width=16,Height=16,Stretch=Stretch.None,
            VerticalAlignment=V.Center,Fill=outline?null:B(Ink),Stroke=outline?B(Ink):null,
            StrokeThickness=1.15,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round
        };
        var text=T(label,14);text.Margin=new Thickness(8,0,0,0);
        return ButtonFor(Line(icon,text),click,false,true);
    }
    static Button Btn(string glyph,string label,Action click,bool primary=false,bool flat=false) {
        var color=primary?"White":Ink;
        var text=T(label,flat?14:16,color);text.Margin=new Thickness(8,0,0,0);
        return ButtonFor(Line(Glyph(glyph,color,flat?16:19),text),click,primary,flat);
    }
    static System.Windows.Shapes.Path ShieldPath(Brush fill,double scale) {
        return new System.Windows.Shapes.Path{Data=Geometry.Parse("M50,1 C39,8 17,17 5,19 L5,44 C5,76 25,96 50,108 C75,96 95,76 95,44 L95,19 C83,17 61,8 50,1 Z"),
            Fill=fill,Stroke=Brushes.White,StrokeThickness=0.8,Stretch=Stretch.Fill,Width=100*scale,Height=116*scale};
    }
    readonly StackPanel body=new StackPanel{Margin=new Thickness(22,8,22,12)};
    readonly TextBlock title=T("正在读取更新状态",30,Ink,true),sub=T("请稍候…",17,Grey);
    readonly TextBlock[] values={T("—"),T("—"),T("—"),T("—")};
    readonly Border toggle=new Border{Width=54,Height=28,CornerRadius=new CornerRadius(14),Background=B(Grey)};
    readonly Border knob=new Border{Width=22,Height=22,Background=Brushes.White,CornerRadius=new CornerRadius(11),Margin=new Thickness(3)};
    readonly Grid shield=new Grid{Height=128,Width=130};
    readonly Button change,refresh,settings;
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
    readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    State state;
    bool busy,exit;
    int days=35,minutes=540;
    bool boot=true;
    void PaintShield(string color,string light) {
        shield.Children.Clear();
        var back=ShieldPath(Gradient(light,color),1.01);back.Opacity=.36;
        back.Effect=new DropShadowEffect{ShadowDepth=0,BlurRadius=22,Color=C(color),Opacity=.65};
        shield.Children.Add(back);shield.Children.Add(ShieldPath(Gradient(light,color),.83));
        var bars=Line();bars.HorizontalAlignment=H.Center;
        for(int i=0;i<2;i++)bars.Children.Add(new Border{Background=Brushes.White,Width=10,Height=33,CornerRadius=new CornerRadius(5),Margin=new Thickness(5,0,5,0)});
        shield.Children.Add(bars);
    }
    App() {
        Title="Windows Update Pause"; Width=530;Height=704; MinWidth=460;MinHeight=480;
        MaxHeight=SystemParameters.WorkArea.Height;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"); UseLayoutRounding=true;
        Background=Gradient("#f5faff","#e2eefc");
        var logo=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        Icon=Imaging.CreateBitmapSourceFromHIcon(logo.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        tray.Icon=logo;tray.Text=Title;tray.MouseDoubleClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)RestoreAndRead();};
        tray.Visible=TrayPolicy.DefaultEnabled;
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开主界面",null,(s,e)=>RestoreAndRead());
        menu.Items.Add("立即刷新",null,async(s,e)=>{Restore();if(state?.Installed==true&&!busy)await Act("refresh");});
        menu.Items.Add(new Forms.ToolStripSeparator());
        var quit=menu.Items.Add("彻底退出",null,(s,e)=>{
            exit=true;
            if(OwnedWindows.Count>0)OwnedWindows[0].Close();
            if(!busy)Close();
        });
        quit.ToolTipText="退出桌面程序，已启用的自动暂停任务继续执行";
        tray.ContextMenuStrip=menu;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=40,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        var layout=new DockPanel();Content=layout;
        var controls=Line();
        foreach(var action in new Action[]{()=>WindowState=WindowState.Minimized,()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,Close}) {
            var b=ButtonFor(Glyph(new[]{"\uE921","\uE922","\uE8BB"}[controls.Children.Count],Ink,12),action,false,true);
            b.Width=46;controls.Children.Add(b);
        }
        WindowChrome.SetIsHitTestVisibleInChrome(controls,true);
        var caption=Pair(Line(new Image{Source=Icon,Width=20,Margin=new Thickness(14,0,10,0)},T(Title,15,Ink,true)),controls);
        caption.Background=B("#55cfe1f9");caption.Height=40;DockPanel.SetDock(caption,Dock.Top);layout.Children.Add(caption);
        layout.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        PaintShield("#657789","#b4c3d1");body.Children.Add(shield);
        title.HorizontalAlignment=sub.HorizontalAlignment=H.Center;
        title.Margin=new Thickness(0,4,0,4);sub.Margin=new Thickness(0,0,0,18);
        body.Children.Add(title);body.Children.Add(sub);
        toggle.Child=knob;knob.HorizontalAlignment=H.Left;
        change=ButtonFor(toggle,Switch,false,true);change.Padding=new Thickness(0);
        System.Windows.Automation.AutomationProperties.SetName(change,"自动暂停更新");
        var row=Pair(Line(Glyph("\uE895"),T("   自动暂停更新",18,Ink,true)),change);row.Height=56;body.Children.Add(Card(row));
        var list=new StackPanel();
        string[] labels={"暂停截止日期","上次自动刷新","下次自动刷新","计划任务状态"};
        string[] glyphs={"\uE787","\uE81C","\uE823","\uE9D5"};
        for(int i=0;i<4;i++) {
            var item=Pair(Line(Glyph(glyphs[i]),T("   "+labels[i])),values[i]);item.Height=42;
            list.Children.Add(new Border{Child=item,BorderBrush=B("#e4e9ef"),BorderThickness=new Thickness(0,0,0,i==3?0:1)});
        }
        body.Children.Add(Card(list));
        refresh=Btn("\uE72C","立即刷新",async()=>await Act(state==null?"status":"refresh"),true);
        var open=Btn("\uE8A7","打开系统更新",()=>{try{Process.Start("ms-settings:windowsupdate");}catch(Exception ex){Error(ex);}});
        var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        refresh.Margin=new Thickness(0,0,6,0);open.Margin=new Thickness(6,0,0,0);
        buttons.Children.Add(refresh);buttons.Children.Add(open);body.Children.Add(buttons);
        var warning=Line(Glyph("\uE7BA","#c27b00",18),T("  暂停更新期间，安全补丁也会推迟安装。",14,Grey));
        warning.Margin=new Thickness(2,17,0,17);body.Children.Add(warning);
        settings=Btn("\uE713","设置",Settings,false,true);
        var footer=Pair(Line(settings,FooterLink(LogPage,"日志",Logs,true),FooterLink(GitHubMark,"GitHub",()=>{try{Process.Start("https://github.com/ZY-OpenSource/Windows-Update-Pause");}catch(Exception ex){Error(ex);}})),T("v1.0.2",13,Grey));
        body.Children.Add(new Border{Child=footer,BorderBrush=B("#cbd7e4"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(0,9,0,0)});
        Loaded+=async(s,e)=>{await Act("status");if(!exit)timer.Start();};
        timer.Tick+=async(s,e)=>{if(IsVisible&&!busy&&IsEnabled)await Act("status",true);};
        Closing+=(s,e)=>{
            switch(TrayPolicy.OnClose(tray.Visible,exit,busy)){
                case CloseMode.Hide: e.Cancel=true;Hide();break;
                case CloseMode.Wait: e.Cancel=true;exit=true;break;
            }
        };
        Closed+=(s,e)=>{timer.Stop();tray.Visible=false;tray.Dispose();menu.Dispose();logo.Dispose();};
    }
    async void RestoreAndRead(){
        bool hidden=!IsVisible;
        Restore();
        if(hidden&&!exit&&!busy)await Act("status",true);
    }
    void Restore(){
        if(exit)return;
        Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        Activate();
    }
    void FinishOperation(){
        busy=false;
        if(exit)Close();
    }
    static string When(string s) {
        var t=State.Date(s);
        if(t==DateTime.MinValue)return "—";
        return (t.Date==DateTime.Today?"今天":t.Date==DateTime.Today.AddDays(1)?"明天":t.ToString("MM月dd日"))+t.ToString(" HH:mm");
    }
    void Render() {
        bool on=state.Installed,good=state.Healthy;
        var expiry=State.Date(state.Expiry);
        bool paused=expiry>DateTime.Now;
        string color=good?Green:on?"#cf7300":"#78879a";
        PaintShield(color,good?"#46e688":on?"#ffc457":"#bac9d8");
        title.Text=good?"Windows 更新已暂停":on?"自动暂停需要检查":paused?"系统已有暂停日期":"自动暂停未开启";
        sub.Inlines.Clear();
        if(paused) {
            sub.Inlines.Add("当前暂停剩余 ");
            sub.Inlines.Add(new System.Windows.Documents.Run(Math.Ceiling((expiry-DateTime.Now).TotalDays).ToString()){Foreground=B(color),FontWeight=FontWeights.Bold});
            sub.Inlines.Add(" 天");
        } else sub.Text=on?"请检查日志和 Windows 更新设置":"开启后将自动顺延暂停日期";
        toggle.Background=B(color);knob.HorizontalAlignment=on?H.Right:H.Left;
        values[0].Text=expiry==DateTime.MinValue?"—":expiry.ToString("yyyy年M月d日");
        values[1].Text=When(state.Last);values[2].Text=When(state.Next);
        values[3].Text=good?"●  正常运行":on?"●  请检查":"未启用";
        values[3].Foreground=B(color);values[3].ToolTip="任务返回值 "+state.Result;
        if(on){days=state.Days;boot=state.Boot;TimeSpan t;if(TimeSpan.TryParse(state.Time,out t))minutes=(int)t.TotalMinutes;}
        refresh.IsEnabled=on;refresh.Opacity=on?1:.45;change.IsEnabled=settings.IsEnabled=true;
        title.ToolTip="依据 Windows 暂停日期和计划任务显示，请在系统更新页核实。";
    }
    void Error(Exception e)=>MessageBox.Show(this,e.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);
    async Task Act(string op,bool quiet=false) {
        if(busy)return;
        busy=true;body.IsEnabled=false;
        try {
            bool success=true;
            if(op!="status") {
                sub.Text="正在应用更改…";
                try {await Engine.Run(op,days,minutes,boot);}
                catch(Exception e){success=false;Error(e);}
            }
            state=await Engine.Read();Render();
            if(IsVisible&&!exit&&success&&op!="status"&&op!="refresh")MessageBox.Show(this,"请点击「打开系统更新」核对 Windows 实际显示的暂停状态。",Title);
        } catch(Exception e) {
            state=null;PaintShield("#bc6600","#ffc457");title.Text="无法读取更新状态";sub.Text="点击立即刷新重试";
            foreach(var v in values)v.Text="—";
            toggle.Background=B(Grey);change.IsEnabled=settings.IsEnabled=false;refresh.IsEnabled=true;refresh.Opacity=1;
            if(!quiet&&IsVisible&&!exit)Error(e);
        } finally {body.IsEnabled=true;FinishOperation();}
    }
    async void Switch() {
        if(state==null||busy)return;
        bool remove=state.Installed;
        string message=remove?"移除计划任务并恢复安装前的六项暂停日期？\n之后手动调整的暂停日期将被覆盖，工具备份和日志将删除。":$"备份当前设置并开启自动暂停？\n每天 {Clock()} 将暂停截止日期顺延至 {days} 天后。"+(boot?"开机时也会刷新。":"")+"\n安全补丁也会推迟，已安排的重启不会取消。";
        if(MessageBox.Show(this,message,Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
            await Act(remove?"undo":"install");
    }
    Window Dialog(string name,StackPanel panel)=>new Window{Owner=this,Title=name,Width=430,SizeToContent=SizeToContent.Height,
        WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("#f4f8fe"),Content=panel,ResizeMode=ResizeMode.NoResize,FontFamily=FontFamily};
    string Clock()=>TimeSpan.FromMinutes(minutes).ToString(@"hh\:mm");
    async void Settings() {
        if(state==null||busy)return;
        var p=new StackPanel{Margin=new Thickness(22)};
        var w=Dialog("设置",p);
        var d=new TextBox{Text=days.ToString(),Width=92,Padding=new Thickness(6),FontSize=15};
        var t=new TextBox{Text=Clock(),Width=92,Padding=new Thickness(6),FontSize=15};
        p.Children.Add(Pair(T("暂停天数（1–35）"),d));
        var time=Pair(T("每日刷新时间（24 小时制）"),t);time.Margin=new Thickness(0,12,0,8);p.Children.Add(time);
        var startup=new CheckBox{IsChecked=boot,Content="开机时刷新",FontSize=15,Margin=new Thickness(0,10,0,10)};
        var show=new CheckBox{IsChecked=tray.Visible,Content="本次关闭窗口时最小化到托盘",FontSize=15,Margin=new Thickness(0,6,0,16)};
        p.Children.Add(startup);p.Children.Add(show);
        var hint=T(state.Installed?"修改刷新计划或天数后将立即刷新暂停日期。":"本次设置将在打开主开关时生效。",13,Grey);
        hint.Margin=new Thickness(0,0,0,12);p.Children.Add(hint);
        p.Children.Add(Btn("\uE74E","保存",()=>{
            int n;TimeSpan at;
            if(!int.TryParse(d.Text,out n)||n<1||n>35||!TimeSpan.TryParseExact(t.Text,@"hh\:mm",CultureInfo.InvariantCulture,out at)){
                MessageBox.Show(w,"请输入 1–35 天和有效时间，如 09:00。");return;
            }
            days=n;minutes=(int)at.TotalMinutes;boot=startup.IsChecked==true;tray.Visible=show.IsChecked==true;w.DialogResult=true;
        },true));
        int oldDays=days,oldMinutes=minutes;
        bool oldBoot=boot;
        if(w.ShowDialog()==true && !exit && state?.Installed==true &&
           (days!=oldDays || minutes!=oldMinutes || boot!=oldBoot))await Act("save");
    }
    async void Logs() {
        if(busy)return;
        busy=true;
        try {
            string log=await Engine.Run("log");
            if(exit||!IsVisible)return;
            var p=new StackPanel{Margin=new Thickness(14)};var w=Dialog("刷新日志 · 最近 150 行",p);w.Width=Math.Min(730,SystemParameters.WorkArea.Width);
            p.Children.Add(new TextBox{IsReadOnly=true,Text=log.Length==0?"暂无刷新记录":log,TextWrapping=TextWrapping.Wrap,
                Height=Math.Min(420,SystemParameters.WorkArea.Height-100),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10),FontSize=14});
            w.ShowDialog();
        } catch(Exception e){Error(e);}finally{FinishOperation();}
    }
    [STAThread] static void Main() {
        bool first;
        using(var guard=new Mutex(true,@"Global\WindowsUpdatePauseDesktopV1",out first)){
            if(!first){MessageBox.Show("程序已在运行，请检查任务栏或系统托盘。");return;}
            try{new Application().Run(new App());}catch(Exception e){MessageBox.Show(e.ToString(),"Windows Update Pause");}
        }
    }
}
