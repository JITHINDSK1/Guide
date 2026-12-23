using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

partial class Guide {
    Qwen worker;
    bool active;
    int generation;
    string pending;
    readonly DispatcherTimer idle=new DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};
    void Reset(){
        idle.Stop();
        generation++;
        StopControl();
        Btn("Confirm").Content="Open";
        active=false;pending=null;
        if(worker!=null)worker.Dispose();
        worker=null;
    }
    void Dismiss(){
        HidePointer();
        if(active)Reset();
        pending=null;
        Get<DockPanel>("TaskPanel").Visibility=Visibility.Collapsed;
        Get<StackPanel>("Samples").Visibility=Visibility.Collapsed;
        input.Focus();
    }
    void Show(string message){
        var status=Get<TextBox>("Status");
        status.Text=message;
        status.ScrollToHome();
        Get<Border>("Handle").Background=new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(230,51,54,56));
        Get<StackPanel>("Samples").Visibility=Visibility.Collapsed;
        Get<DockPanel>("TaskPanel").Visibility=Visibility.Visible;
        Btn("Confirm").Visibility=pending==null?Visibility.Collapsed:Visibility.Visible;
        Btn("StopTask").Content=active?"\uE71A":"\uE711";
        Btn("StopTask").ToolTip=active?"Stop and unload Qwen":"Dismiss";
    }
    partial void SetupAgent(){
        idle.Tick+=delegate{if(!active)ResetWorker();};
        window.Closed+=delegate{Reset();};
        Get<DockPanel>("TaskPanel").IsVisibleChanged+=delegate{
            if(Get<DockPanel>("TaskPanel").Visibility==Visibility.Collapsed)
                Get<Border>("Handle").Background=new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(128,51,54,56));
        };
        Btn("Send").Click+=delegate{Submit(false);};
        Btn("StopTask").Click+=delegate{Dismiss();};
        Btn("Confirm").Click+=delegate{if(approval!=null)approval.TrySetResult(true);else if(pending!=null)Launch(pending);};
        window.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){
                e.Handled=true;
                if(e.IsRepeat)return;
                if(Get<DockPanel>("TaskPanel").IsVisible || Get<StackPanel>("Samples").IsVisible)Dismiss();
                else window.WindowState=WindowState.Minimized;
            } else if(e.Key==Key.Enter && input.IsKeyboardFocusWithin){
                e.Handled=true;
                if(!e.IsRepeat)Submit((Keyboard.Modifiers & ModifierKeys.Control)!=0,false,(Keyboard.Modifiers & (ModifierKeys.Control|ModifierKeys.Shift))==(ModifierKeys.Control|ModifierKeys.Shift));
            }
        };
    }
    void ResetWorker(){
        idle.Stop();
        if(worker!=null)worker.Dispose();
        worker=null;
    }
    static string Target(string answer){
        var match=Regex.Match(answer,@"^OPEN (calculator|notepad|explorer|downloads|settings|paint|vscode)$",RegexOptions.IgnoreCase);
        return match.Success?match.Groups[1].Value.ToLowerInvariant():null;
    }
    static string Direct(string command){
        var m=Regex.Match(command,@"^(open|start|launch) (?:the )?(calculator|calc|notepad|file explorer|explorer|downloads|settings|paint|vs code|vscode)[.!]?$",RegexOptions.IgnoreCase);
        if(!m.Success)return null;
        var id=m.Groups[2].Value.ToLowerInvariant().Replace("file ","").Replace("vs code","vscode");
        return Target("OPEN "+(id=="calc"?"calculator":id));
    }
    static string AppPath(string id){
        var system=Environment.SystemDirectory;
        switch(id){
            case "calculator":return Path.Combine(system,"calc.exe");
            case "paint":return Path.Combine(system,"mspaint.exe");
            case "notepad":return Path.Combine(system,"notepad.exe");
            case "explorer":case "downloads":return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
            case "settings":return "ms-settings:";
            case "vscode":
                var code=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Microsoft VS Code\Code.exe");
                return File.Exists(code)?code:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Microsoft VS Code\Code.exe");
            default:throw new ArgumentException("Unsupported app.");
        }
    }
    void Launch(string id){
        pending=null;
        try {
            Process.Start(new ProcessStartInfo(AppPath(id),id=="downloads"?"shell:Downloads":""){UseShellExecute=true});
            Dismiss();
        }catch(Exception ex){Show("Can't open "+id+". "+ex.Message);}
    }
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    static string Capture(XY? mark=null){
        using(var image=new Bitmap(GetSystemMetrics(0),GetSystemMetrics(1))){
            using(var graphics=Graphics.FromImage(image)){
                graphics.CopyFromScreen(0,0,0,0,image.Size);
                if(mark.HasValue){
                    var p=mark.Value;
                    graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using(var border=new Pen(Color.Black,8))
                    using(var ring=new Pen(Color.Magenta,5)){
                        graphics.DrawEllipse(border,p.x-28,p.y-28,56,56);
                        graphics.DrawEllipse(ring,p.x-28,p.y-28,56,56);
                    }
                }
            }
            using(var bytes=new MemoryStream()){
                image.Save(bytes,ImageFormat.Jpeg);
                return Convert.ToBase64String(bytes.ToArray());
            }
        }
    }
    void Warm(){
        if(active)return;
        if(worker!=null && worker.Loaded){Show("Qwen ready");return;}
        Submit(false,true);
    }
    async void Submit(bool screen,bool warm=false,bool point=false){
        string text=warm?"Reply with just OK.":input.Text.Trim();
        XY spot=new XY();
        if(point){
            GetCursorPos(out spot);
            if(spot.x<0 || spot.y<0 || spot.x>=GetSystemMetrics(0) || spot.y>=GetSystemMetrics(1)){
                Show("Point on the primary screen.");return;
            }
            text="Focus on the center of the magenta ring. "+(text.Length==0?"What is this control for?":text);
        }
        if(text.Length==0){
            if(!active)Get<StackPanel>("Samples").Visibility=Visibility.Visible;
            return;
        }
        if(active)Reset();
        HidePointer();
        pending=null;
        if(!warm)input.Clear();
        input.Focus();
        var direct=screen?null:Direct(text);
        if(direct!=null){Launch(direct);return;}
        int current=++generation;
        active=true;
        idle.Stop();
        try{
            if(!screen && !warm && IsDesktop(text)){await Desktop(text,current);return;}
            string image=null;
            if(screen){
                window.Opacity=0;
                try{
                    await Task.Delay(120);
                    if(current!=generation)return;
                    image=Capture(point?(XY?)spot:null);
                }finally{window.Opacity=1;}
            }
            if(worker==null)worker=new Qwen();
            Show(worker.Loaded?(screen?"Reading screen…":"Thinking…"):"Loading Qwen 3.5 · 9B…");
            var answer=await worker.Ask(text,image);
            if(current!=generation)return;
            if(point && answer.Length>0){
                await PointTo(spot,answer.Length>115?answer.Substring(0,112)+"…":answer,current);
                if(current!=generation)return;
                int ticket=narration;
                var hide=new DispatcherTimer{Interval=TimeSpan.FromSeconds(12)};
                hide.Tick+=delegate{hide.Stop();if(ticket==narration)HidePointer();};
                hide.Start();
            }
            active=false;
            idle.Start();
            if(warm){Show("Qwen ready");return;}
            pending=screen?null:Target(answer);
            Show(pending!=null?"Open "+pending+"?":answer.Length==0?"No answer. Try again.":answer);
        }catch(Exception ex){
            if(current!=generation)return;
            Reset();Show(ex.Message);
        }
    }
}
