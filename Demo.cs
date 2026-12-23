using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

partial class Guide {
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly DispatcherTimer collapse=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
    int ticks;
    bool active,paused;
    DateTime escape;
    string[] steps;
    partial void SetupDemo(){
        timer.Interval=TimeSpan.FromMilliseconds(100);
        timer.Tick+=delegate{Advance();};
        collapse.Tick+=delegate{collapse.Stop();Get<DockPanel>("TaskPanel").Visibility=Visibility.Collapsed;};
        window.Closed+=delegate{timer.Stop();collapse.Stop();};
        Btn("Send").Click+=delegate{Submit();};
        Btn("Pause").Click+=delegate{TogglePause();};
        Btn("StopTask").Click+=delegate{
            if(active) Finish(false); else Get<DockPanel>("TaskPanel").Visibility=Visibility.Collapsed;
            input.Focus();
        };
        window.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){
                e.Handled=true;
                if(e.IsRepeat)return;
                if(active){
                    var now=DateTime.UtcNow;
                    if((now-escape).TotalMilliseconds<850)Finish(false);
                    else escape=now;
                } else if(Get<StackPanel>("Samples").IsVisible) Get<StackPanel>("Samples").Visibility=Visibility.Collapsed;
                else window.WindowState=WindowState.Minimized;
            } else if(e.Key==Key.Enter && input.IsKeyboardFocusWithin){
                e.Handled=true;
                if(!e.IsRepeat)Submit();
            }
        };
    }
    void Submit(){
        string command=input.Text.Trim();
        input.Focus();
        if(command.Length==0){
            Get<StackPanel>("Samples").Visibility=Visibility.Visible;return;
        }
        var request=command.ToLowerInvariant();
        steps=new[]{active?"Changing direction…":"Reading your request…",
            request.Contains("pdf")?"Checking Downloads…":request.Contains("code")?"Looking for recent projects…":"Planning the next step…",
            request.Contains("pdf")?"Sorting PDFs by date…":request.Contains("code")?"Preparing VS Code…":"Previewing the action…"};
        collapse.Stop();
        active=true; paused=false; ticks=0; escape=DateTime.MinValue;
        Get<DockPanel>("TaskPanel").ToolTip=command;
        Get<TextBlock>("Hint").Text="Change direction…";
        Get<StackPanel>("Samples").Visibility=Visibility.Collapsed;
        Get<DockPanel>("TaskPanel").Visibility=Visibility.Visible;
        Btn("StopTask").Content="\uE71A";
        Btn("StopTask").ToolTip="Stop (Esc twice while focused)";
        Btn("Pause").Visibility=Visibility.Visible;
        input.Clear();
        Paint();
        timer.Start();
    }
    void Advance(){
        if(!active||paused)return;
        if(++ticks>=90) Finish(true);
        else Paint();
    }
    void Paint(){
        Get<TextBlock>("Status").Text=paused?"Paused":steps[ticks/30];
        Btn("Pause").Content=paused?"\uE768":"\uE769";
        Btn("Pause").ToolTip=paused?"Resume":"Pause";
        Get<Ellipse>("Dot").Fill=paused?Brushes.Goldenrod:Brushes.LightSkyBlue;
        var scale=(ScaleTransform)Get<Border>("Progress").RenderTransform;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(ticks/90.0,TimeSpan.FromMilliseconds(105)));
    }
    void TogglePause(){
        if(!active)return;
        paused=!paused;
        if(paused)timer.Stop();else timer.Start();
        Paint();input.Focus();
    }
    void Finish(bool completed){
        timer.Stop();active=paused=false;
        Get<TextBlock>("Status").Text=completed?"Demo complete":"Demo stopped";
        Get<Ellipse>("Dot").Fill=completed?Brushes.Aquamarine:Brushes.Silver;
        Btn("Pause").Visibility=Visibility.Collapsed;
        Btn("StopTask").Content="\uE711";
        Btn("StopTask").ToolTip="Dismiss";
        Get<TextBlock>("Hint").Text="Control computer";
        var scale=(ScaleTransform)Get<Border>("Progress").RenderTransform;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
        scale.ScaleX=completed?1:0;
        collapse.Start();
    }
}
