using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.IO;

partial class Guide {
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    static async Task Glide(IntPtr h,XY to,bool click,int run,Guide owner){
        Guard(h);
        XY from;GetCursorPos(out from);
        XY last=from;
        for(int i=1;i<=22;i++){
            await Task.Delay(12);
            owner.CheckRun(run); Guard(h); Unmoved(last);
            double t=i/22.0; t=t*t*(3-2*t);
            last=new XY{x=from.x+(int)Math.Round((to.x-from.x)*t),y=from.y+(int)Math.Round((to.y-from.y)*t)};
            if(!SetCursorPos(last.x,last.y))throw new Exception("Cannot move the pointer.");
        }
        if(!click)return;
        await Task.Delay(70);
        owner.CheckRun(run); Guard(h); Unmoved(to);
        if(GetAncestor(WindowFromPoint(to),2)!=h)throw new Exception("Target covered. Move Guide or the covering window.");
        var down=new Packet();down.data.mouse.flags=2;
        var up=down;up.data.mouse.flags=4;
        SendPair(down,up);
    }
    // Explicit integration test. Only target a window created by this process.
    async Task InputTest(){
        var box=new TextBox{Height=45,Margin=new Thickness(25),FontSize=18};
        AutomationProperties.SetName(box,"Guide test input");
        var parent=new StackPanel();
        parent.Children.Add(new TextBlock{Text="Guide input check · Esc stops",Margin=new Thickness(20)});
        parent.Children.Add(box);
        var fixture=new Window{Title="Guide test field",Width=420,Height=200,Content=parent,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true};
        XY start;GetCursorPos(out start);
        try{
            for(int trial=0;trial<20;trial++){
                GetCursorPos(out start);
                await Task.Delay(450);
                XY after;GetCursorPos(out after);
                if(after.Equals(start))break;
                if(trial==19)throw new Exception("Mouse busy");
            }
            fixture.Show();fixture.Activate();
            var h=new WindowInteropHelper(fixture).Handle;
            await Task.Delay(450);
            SetForegroundWindow(h);
            await Task.Delay(300);
            if(GetForegroundWindow()!=h){
                var pt=fixture.PointToScreen(new Point(45,45));
                var pos=new XY{x=(int)pt.X,y=(int)pt.Y};
                if(GetAncestor(WindowFromPoint(pos),2)!=h || GetAsyncKeyState(27)<0)throw new Exception("Fixture obscured");
                SetCursorPos(pos.x,pos.y);
                Unmoved(pos);
                if(GetAncestor(WindowFromPoint(pos),2)!=h)throw new Exception("Fixture moved");
                var down=new Packet();down.data.mouse.flags=2;
                var up=down;up.data.mouse.flags=4;
                SendPair(down,up);
                await Task.Delay(200);
            }
            Check(GetForegroundWindow()==h,"Fixture did not receive foreground");
            Guard(h);
            var p=await Task.Run(()=>Locate(h,"Guide test input",false,false));
            bool clicked=false;
            box.PreviewMouseDown+=delegate{clicked=true;};
            await Glide(h,p,true,generation,this);
            await Task.Delay(160);
            Check(clicked && box.IsKeyboardFocused,"Real mouse click");
            await TypeLiteral(h,"Guide 42 + Ω",generation,false);
            await Task.Delay(200);
            Check(box.Text=="Guide 42 + Ω","Unicode keyboard input: "+box.Text);
            Unmoved(p);
            SetCursorPos(start.x,start.y);
            File.WriteAllText("input-test.log","PASS: named control, pointer, click and Unicode typing");
        }catch(Exception ex){File.WriteAllText("input-test.log",ex.ToString());Environment.ExitCode=1;}
        finally{fixture.Close();}
    }
}
