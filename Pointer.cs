using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Diagnostics;

partial class Guide {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int ExStyle(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr h,int index,int value);
    Window pointer;
    TextBlock caption;
    Border note;
    XY lastPoint;
    int narration;
    void HidePointer(){
        narration++;
        if(pointer!=null){pointer.Close();pointer=null;}
    }
    static SolidColorBrush Ink(string s){return (SolidColorBrush)new BrushConverter().ConvertFromString(s);}
    void CreatePointer(bool left,bool above){
        var canvas=new Canvas{IsHitTestVisible=false};
        pointer=new Window{Width=324,Height=178,Topmost=true,AllowsTransparency=true,WindowStyle=WindowStyle.None,
            Background=Brushes.Transparent,ShowActivated=false,Focusable=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Content=canvas};
        var overlay=pointer;
        overlay.SourceInitialized+=delegate{
            var hwnd=new WindowInteropHelper(overlay).Handle;
            SetStyle(hwnd,-20,ExStyle(hwnd,-20)|0x08000000|0x20|0x80);
        };
        double x=left?298:26,y=above?152:26;
        var ring=new Ellipse{Width=30,Height=30,Stroke=Ink("#86E8FF"),StrokeThickness=2,Fill=Ink("#253790FF"),
            RenderTransformOrigin=new Point(.5,.5)};
        var scale=new ScaleTransform();
        ring.RenderTransform=scale;
        var pulse=new DoubleAnimation(.82,1.26,TimeSpan.FromMilliseconds(850)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,pulse);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,pulse);
        canvas.Children.Add(ring);Canvas.SetLeft(ring,x-15);Canvas.SetTop(ring,y-15);
        var arrow=new Path{Data=Geometry.Parse("M0,0 L7,23 L11,15 L18,23 L22,19 L15,12 L24,9 Z"),
            Stroke=Brushes.White,StrokeThickness=1.65,StrokeLineJoin=PenLineJoin.Round,Fill=Ink("#427BFF"),
            RenderTransform=new ScaleTransform(left?-1:1,above?-1:1)};
        canvas.Children.Add(arrow);Canvas.SetLeft(arrow,x);Canvas.SetTop(arrow,y);
        caption=new TextBlock{Foreground=Brushes.White,FontFamily=new FontFamily("Segoe UI"),FontSize=13,TextWrapping=TextWrapping.Wrap,
            MaxWidth=218,MaxHeight=96,TextTrimming=TextTrimming.CharacterEllipsis};
        note=new Border{Child=caption,Background=Ink("#F1182239"),BorderBrush=Ink("#8D95C3FF"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(12),Padding=new Thickness(12,7,12,8)};
        canvas.Children.Add(note);
        if(left)Canvas.SetRight(note,55);else Canvas.SetLeft(note,55);
        if(above)Canvas.SetBottom(note,45);else Canvas.SetTop(note,45);
    }
    void Say(string message){
        if(pointer==null)return;
        caption.Text=message;
        note.Visibility=Visibility.Visible;
        note.Measure(new Size(250,125));
        note.Width=note.DesiredSize.Width;
        note.Height=note.DesiredSize.Height;
        var anim=new StringAnimationUsingKeyFrames();
        for(int i=1;i<=message.Length;i++){
            if(Char.IsHighSurrogate(message[i-1]))continue;
            anim.KeyFrames.Add(new DiscreteStringKeyFrame(message.Substring(0,i),KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i*16))));
        }
        caption.BeginAnimation(TextBlock.TextProperty,anim);
    }
    async Task PointTo(XY target,string message,int run){
        CheckRun(run);
        var source=PresentationSource.FromVisual(window);
        var m=source.CompositionTarget.TransformFromDevice;
        var end=m.Transform(new Point(target.x,target.y));
        bool left=end.X>SystemParameters.PrimaryScreenWidth-320;
        bool above=end.Y>SystemParameters.PrimaryScreenHeight-180;
        var start=pointer==null?new Point(window.Left+window.Width/2,window.Top+45):m.Transform(new Point(lastPoint.x,lastPoint.y));
        HidePointer();
        CreatePointer(left,above);
        lastPoint=target;
        note.Visibility=Visibility.Hidden;
        var overlay=pointer;
        int token=narration;
        var timer=Stopwatch.StartNew();
        for(;;){
            CheckRun(run);
            if(token!=narration)throw new OperationCanceledException();
            double f=Math.Min(1,timer.Elapsed.TotalMilliseconds/360);
            double k=f*f*(3-2*f);
            overlay.Left=start.X+(end.X-start.X)*k-(left?298:26);
            overlay.Top=start.Y+(end.Y-start.Y)*k-(above?152:26);
            if(!overlay.IsVisible)overlay.Show();
            if(f>=1)break;
            await Task.Delay(12);
        }
        Say(message);
    }
    static AutomationElement ElementAt(IntPtr h,XY point){
        if(GetAncestor(WindowFromPoint(point),2)!=h)throw new Exception("The target is covered or outside this app.");
        int pid;GetWindowThreadProcessId(h,out pid);
        var el=AutomationElement.FromPoint(new Point(point.x,point.y));
        if(el==null || el.Current.ProcessId!=pid || el.Current.IsOffscreen || !el.Current.IsEnabled)
            throw new Exception("The control changed. Try again.");
        return el;
    }
    async Task<bool> ActivateAt(IntPtr h,XY p,int run,bool edit=false){
        CheckRun(run);Guard(h);
        HidePointer();
        return await Task.Run(()=>ApplyControl(ElementAt(h,p),edit,()=>{CheckRun(run);Guard(h);}));
    }
    static bool ApplyControl(AutomationElement e,bool edit,Action validate){
            if(e.Current.ControlType==ControlType.Text || e.Current.ControlType==ControlType.Image){
                var parent=TreeWalker.ControlViewWalker.GetParent(e);
                if(parent!=null && parent.Current.ProcessId==e.Current.ProcessId && parent.Current.IsEnabled &&
                    (parent.Current.ControlType==ControlType.Button || parent.Current.ControlType==ControlType.Hyperlink ||
                     parent.Current.ControlType==ControlType.ListItem || parent.Current.ControlType==ControlType.TabItem))
                    e=parent;
            }
            object pattern;
            validate();
            if(edit && !SearchField(e))return false;
            if(e.Current.ControlType==ControlType.Edit && !e.Current.IsPassword){
                e.SetFocus();return true;
            }
            if(e.TryGetCurrentPattern(InvokePattern.Pattern,out pattern)){
                validate();
                ((InvokePattern)pattern).Invoke();return true;
            }
            if(e.TryGetCurrentPattern(SelectionItemPattern.Pattern,out pattern)){
                validate();
                ((SelectionItemPattern)pattern).Select();return true;
            }
            return false;
    }
    async Task WaitForUser(string message,string button,int run){
        CheckRun(run);
        approval=new TaskCompletionSource<bool>();
        var wait=approval.Task;
        Show(message);
        Btn("Confirm").Content=button;
        Btn("Confirm").Visibility=Visibility.Visible;
        if(await Task.WhenAny(wait,Task.Delay(90000))!=wait)throw new Exception("Step timed out.");
        await wait;CheckRun(run);
        approval=null;
        Btn("Confirm").Visibility=Visibility.Collapsed;
        Btn("Confirm").Content="Open";
    }
    async Task ManualPoint(IntPtr h,XY p,string message,int run){
        await PointTo(p,message,run);
        await WaitForUser("Your turn · Esc stops","Next",run);
        HidePointer();
        if(!SetForegroundWindow(h))throw new Exception("Refocus the target app.");
        await Task.Delay(260);CheckRun(run);
    }
}
