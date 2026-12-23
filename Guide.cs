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
        window.WindowState=WindowState.Normal;
        window.Activate();
        input.Focus();
    }
    Guide() {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Guide.xaml"))
            window=(Window)XamlReader.Load(stream);
        input=Get<TextBox>("Input");
        var area=SystemParameters.WorkArea;
        window.Width=Math.Min(area.Width,322);
        window.Left=area.Left+(area.Width-window.Width)/2;
        window.SizeChanged+=(s,e)=>window.Top=Math.Max(area.Top,Math.Min(area.Bottom-8, e.PreviousSize.Height>0 ? window.Top+e.PreviousSize.Height : area.Bottom-8)-e.NewSize.Height);
        window.SourceInitialized+=delegate {
            var source=(HwndSource)PresentationSource.FromVisual(window);
            handle=source.Handle;
            source.AddHook(delegate(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
                if(msg==0x312 && w.ToInt32()==1){Summon(); handled=true;}
                return IntPtr.Zero;
            });
            if(RegisterHotKey(handle,1,0x4003,0x47)){
                window.Title="Guide · UI demo (Ctrl + Alt + G)";
                window.Closed+=delegate { UnregisterHotKey(handle,1); };
            }
        };
        var bar=Get<Border>("Handle");
        bar.MouseLeftButtonDown+=(s,e)=>{if(!e.Handled)window.DragMove();};
        var menu=new ContextMenu();
        var examples=new MenuItem{Header="Try a demo"};
        var hide=new MenuItem{Header="Minimize"};
        var quit=new MenuItem{Header="Quit Guide"};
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
            window.Top=Math.Max(area.Top,area.Bottom-window.ActualHeight-8);
            input.Focus();
        };
        SetupDemo();
    }
    partial void SetupDemo();
    [STAThread] static void Main(string[] args){
        var app=new Application();
        var guide=new Guide();
        if(Array.IndexOf(args,"--test")>=0){
            try { guide.Test(); }
            catch(Exception ex){ File.WriteAllText("test.log",ex.ToString()); Environment.ExitCode=1; }
            return;
        }
        app.Run(guide.window);
    }
}
