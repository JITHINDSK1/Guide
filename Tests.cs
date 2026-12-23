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
        Submit();
        Check(!active,"Empty request");
        input.Text="Open my latest project in VS Code";
        Submit();
        Advance();TogglePause();Advance();
        Check(ticks==1 && paused,"Pause");
        TogglePause();Advance();
        Check(ticks==2,"Resume");
        input.Text="Find the newest PDF in Downloads";
        Submit();
        Check(ticks==0 && steps[0].StartsWith("Changing"),"Redirect");
        for(int i=0;i<45;i++)Advance();
        var progress=(ScaleTransform)Get<Border>("Progress").RenderTransform;
        progress.BeginAnimation(ScaleTransform.ScaleXProperty,null);
        progress.ScaleX=ticks/90.0;
        Snapshot("task");
        Check(Math.Abs(bar.ActualHeight-73)<=2,"Compact progress row "+bar.RenderSize);
        Finish(false);
        Check(!timer.IsEnabled && !active,"Stop");
        input.Text="Another demo";
        Submit();
        for(int i=0;i<90;i++)Advance();
        Check(!active && Get<TextBlock>("Status").Text.StartsWith("Demo complete"),"Completion");
    }
}
