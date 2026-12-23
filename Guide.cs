using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.IO;

partial class Guide {
    Window window;
    TextBox input;
    T Get<T>(string name) where T:class { return (T)window.FindName(name); }
    Button Btn(string name) { return Get<Button>(name); }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    IntPtr handle;
    void Summon() {
        if(GetForegroundWindow()!=handle)previous=GetForegroundWindow();
        window.WindowState=WindowState.Normal;
        window.Activate();
        input.Focus();
    }
    Guide() {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Guide.xaml"))
            window=(Window)XamlReader.Load(stream);
        input=Get<TextBox>("Input");
        var area=SystemParameters.WorkArea;
        window.Width=Math.Min(area.Width,window.Width);
        window.Left=area.Left+(area.Width-window.Width)/2;
        window.Top=area.Top;
        window.SourceInitialized+=delegate {
            var source=(HwndSource)PresentationSource.FromVisual(window);
            handle=source.Handle;
            source.AddHook(delegate(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
                if(msg==6 && (w.ToInt32() & 65535)!=0 && l!=IntPtr.Zero && l!=handle && !controlling)
                    previous=l;
                if(msg==0x312 && w.ToInt32()==2 && controlling){Reset();Show("Stopped");handled=true;}
                if(msg==0x312 && w.ToInt32()==1){Summon(); handled=true;}
                return IntPtr.Zero;
            });
            if(RegisterHotKey(handle,1,0x4003,0x47)){
                window.Title="Guide · Qwen 3.5 (Ctrl + Alt + G)";
                window.Closed+=delegate { UnregisterHotKey(handle,1); };
            }
        };
        var bar=Get<Border>("Handle");
        Get<Border>("MoveGrip").MouseLeftButtonDown+=(s,e)=>{
            e.Handled=true;
            if(e.LeftButton==MouseButtonState.Pressed)window.DragMove();
        };
        var menu=new ContextMenu();
        var examples=new MenuItem{Header="Examples"};
        var hide=new MenuItem{Header="Minimize"};
        var quit=new MenuItem{Header="Quit Guide"};
        var unload=new MenuItem{Header="Unload Qwen"};
        unload.Click+=delegate{Dismiss();Reset();ResetWorker();Show("Qwen unloaded");};
        var warm=new MenuItem{Header="Warm up Qwen"};
        warm.Click+=delegate{Warm();};
        menu.Items.Add(warm);
        menu.Items.Add(unload);
        menu.Items.Add(examples);menu.Items.Add(hide);menu.Items.Add(quit);
        bar.ContextMenu=menu;
        window.PreviewMouseRightButtonUp+=(s,e)=>{
            e.Handled=true;
            menu.PlacementTarget=bar;
            menu.IsOpen=true;
        };
        quit.Click+=delegate{window.Close();};
        hide.Click+=delegate{window.WindowState=WindowState.Minimized;};
        input.TextChanged+=delegate{Get<TextBlock>("Hint").Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
        examples.Click+=delegate{
            Get<StackPanel>("Samples").Visibility=Visibility.Visible;
            input.Focus();
        };
        foreach(string id in new[]{"One","Two"})
            Btn(id).Click+=(s,e)=>{input.Text=(string)((Button)s).Content;input.CaretIndex=input.Text.Length;Get<StackPanel>("Samples").Visibility=Visibility.Collapsed;input.Focus();};
        window.Loaded+=delegate{
            input.Focus();
        };
        SetupAgent();
    }
    partial void SetupAgent();
    [STAThread] static void Main(string[] args){
        var app=new Application();
        var guide=new Guide();
        if(Array.IndexOf(args,"--overlay-test")>=0){
            app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            app.Startup+=async delegate{await guide.OverlayTest();app.Shutdown(Environment.ExitCode);};
            app.Run();return;
        }
        if(Array.IndexOf(args,"--input-test")>=0){
            app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            app.Startup+=async delegate{await guide.InputTest();app.Shutdown(Environment.ExitCode);};
            app.Run();return;
        }
        if(Array.IndexOf(args,"--test")>=0){
            try {
                guide.Test();
                if(Array.IndexOf(args,"--probe")>=0)System.Threading.Tasks.Task.Run(new Func<System.Threading.Tasks.Task>(Probe)).GetAwaiter().GetResult();
            }
            catch(Exception ex){ File.WriteAllText("test.log",ex.ToString()); Environment.ExitCode=1; }
            return;
        }
        bool first;
        using(var instance=new System.Threading.Mutex(true,@"Local\GuideDesktopQwen",out first)){
            if(!first)return;
            guide.window.Loaded+=delegate{guide.Warm();};
            app.Run(guide.window);
        }
    }
}
