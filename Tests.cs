using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

partial class Guide {
    void Snapshot(string name){
        var panel=(FrameworkElement)window.Content;
        Get<DockPanel>("TaskPanel").InvalidateMeasure();
        ((Border)panel).Child.InvalidateMeasure();
        panel.InvalidateMeasure();
        panel.Measure(new Size(window.Width,double.PositiveInfinity));
        panel.Arrange(new Rect(0,0,window.Width,panel.DesiredSize.Height));
        panel.UpdateLayout();
        var image=new RenderTargetBitmap((int)window.Width,(int)Math.Ceiling(panel.DesiredSize.Height),96,96,PixelFormats.Pbgra32);
        image.Render(panel);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using(var file=File.Create(name+".png"))png.Save(file);
    }
    void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
    }
    void Test(){
        var area=SystemParameters.WorkArea;
        Check(window.Top==area.Top && Math.Abs(window.Left+window.Width/2-area.Left-area.Width/2)<1,"Top center");
        Snapshot("idle");
        var bar=Get<Border>("Handle");
        Check(Math.Abs(bar.ActualWidth-250)<=1 && Math.Abs(bar.ActualHeight-38)<=1,"Idle pill dimensions "+bar.RenderSize);
        var grip=Get<Border>("MoveGrip");
        Check(grip.ActualWidth>=21 && grip.ActualHeight>=37 && grip.IsHitTestVisible,"Drag grip target");

        Check(Direct("Open Calculator")=="calculator" && Direct("start VS Code")=="vscode","Launch map");
        Check(Direct("Open Calculator & dir")==null && Target("OPEN notepad extra")==null,"Reject unexpected arguments");
        Check(File.Exists(AppPath("calculator")),"Windows Calculator");
        Check(TelegramRequest("Open Telegram in Brave")=="","Telegram launch");
        Check(TelegramRequest("Open Telegram in Brave and open group Study Team")=="Study Team","Telegram group");
        Check(TelegramRequest("Open Study Team in Telegram")=="Study Team","Chat shortcut");
        Check(TelegramRequest("Explain Telegram")==null,"Question");
        Check(IsDesktop("/guide Find Search") && IsDesktop("Show me how to save") && IsDesktop("Point to Search"),"Coaching routes");
        Check(IsDesktop("/drive Click Search") && NormalizeMotion("Move the mouse to 600, 350")=="Move to 600, 350","Physical drive");
        string app,query;
        Check(ParseLaunch("Brave",out app,out query) && app=="Brave" && query==null,"Bare Brave");
        Check(ParseLaunch("Can you launch Brave and perform a web search for Windows keyboard shortcuts",out app,out query) && query=="Windows keyboard shortcuts","Compound search");
        Check(ParseLaunch("search for city maps in Brave",out app,out query) && query=="city maps","Search suffix");
        Check(ParseLaunch("open Brave and search cats",out app,out query) && query=="cats","Simple search");
        Check(ParseLaunch("open ExampleMissingGuideApp",out app,out query) && Shortcut(app)==null,"Missing application");
        Check(!ParseLaunch("what is Brave?",out app,out query),"Question");
        Check(!ParseLaunch("Open Telegram in Brave",out app,out query),"Keep Telegram route");
        Check(ParseLaunch("open brave and search for coursera and open my profile in it",out app,out query),"Coursera launch");
        var course=SplitSearch(query);
        Check(course.Terms=="coursera" && course.Next=="open my profile in it" && course.Goal().Contains(course.Next),"Search and navigate");
        Check(SplitSearch("research and development").Next==null,"Conjunction literal");
        Check(SplitSearch("free and open source tools").Next==null,"Open source literal");
        Check(SplitSearch("dogs and cats, then open the first result").Terms=="dogs and cats","Comma split");
        Check(SplitSearch("Java and then click Documentation").Next=="click Documentation","Follow-up");
        Check(ParseLaunch("search for \"click and open\" and visit the website",out app,out query) && SplitSearch(query).Terms=="click and open","Quoted search");
        Check(SplitSearch("music and art").Terms=="music and art","Unchanged simple search");
        Show("Thinking…");
        Snapshot("task");
        Dismiss();
        Check(!active && Get<DockPanel>("TaskPanel").Visibility==Visibility.Collapsed,"Dismiss");
    }
    static async System.Threading.Tasks.Task Probe(){
        using(var q=new Qwen()){
            var result=await q.Ask("Please launch the calculator for me",null);
            int pid=q.Pid;
            File.WriteAllText("probe.log",result+" PID "+pid+" weights "+q.Weights+" GPU MiB "+q.Vram+" seconds "+q.Seconds);
            try{await q.Ask("discard",null,false,false,()=>false);throw new Exception("Stale request ran");}catch(OperationCanceledException){}
            if(!q.Loaded)throw new Exception("Cancel lost worker");
            if(Target(result)!="calculator")throw new Exception("Unexpected action "+result);
            var answer=await q.Ask("What text do you see? Read it exactly.",Convert.ToBase64String(File.ReadAllBytes("idle.png")));
            File.AppendAllText("probe.log",Environment.NewLine+answer);
            var action=await q.Ask("Goal: Click the arrow button on the right.",Convert.ToBase64String(File.ReadAllBytes("idle.png")),true);
            File.AppendAllText("probe.log",Environment.NewLine+action);
            if(!System.Text.RegularExpressions.Regex.IsMatch(action,@"^CLICK [0-9]+[ ,]+[0-9]+$"))throw new Exception("Planner format: "+action);
            var help=await q.Ask("Goal: Show me how to submit this command",Convert.ToBase64String(File.ReadAllBytes("idle.png")),true,true);
            File.AppendAllText("probe.log",Environment.NewLine+help);
            if(!System.Text.RegularExpressions.Regex.IsMatch(help,@"^CLICK [0-9]+[ ,]+[0-9]+ .+"))throw new Exception("Coaching format: "+help);
            File.AppendAllText("probe.log",Environment.NewLine+"PID "+q.Pid+" weights "+q.Weights+" GPU MiB "+q.Vram+" seconds "+q.Seconds);
            if(q.Pid!=pid || q.Vram==0)throw new Exception("GPU worker changed");
            if(!answer.ToLowerInvariant().Contains("control computer"))throw new Exception("Image test returned "+answer);
        }
    }
}
