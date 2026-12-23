using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Threading.Tasks;

partial class Guide {
    async Task OverlayTest(){
        var action=new Button{Content="Search",Width=100,Height=42};
        bool called=false;
        action.Click+=delegate{called=true;};
        var test=new Window{Title="Guide · pointer check",Width=460,Height=250,Content=action,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true};
        try{
            window.ShowActivated=false;window.Show();
            test.Show();test.Activate();
            await Task.Delay(300);
            var h=new WindowInteropHelper(test).Handle;
            var mid=action.PointToScreen(new Point(50,21));
            var point=new XY{x=(int)mid.X,y=(int)mid.Y};
            XY before,after;GetCursorPos(out before);
            var focused=GetForegroundWindow();
            await PointTo(point,"Click Search, then choose Next.",generation);
            await Task.Delay(700);
            Check(GetForegroundWindow()==focused,"Focus changed");
            Check(GetAncestor(WindowFromPoint(point),2)==h,"Overlay blocked target");
            Check(caption.Text=="Click Search, then choose Next.","Incomplete caption");
            var png=new PngBitmapEncoder();
            var bmp=new RenderTargetBitmap(324,178,96,96,PixelFormats.Pbgra32);
            bmp.Render((Visual)pointer.Content);png.Frames.Add(BitmapFrame.Create(bmp));
            using(var file=File.Create("pointer.png"))png.Save(file);
            GetCursorPos(out after);
            File.WriteAllText("overlay.log","PASS: transparent hit test, caption, focus. Cursor unchanged: "+before.Equals(after));
            {
                HidePointer();
                Check(await Task.Run(()=>ApplyControl(ElementAt(h,point),false,delegate{
                    Check(GetAncestor(WindowFromPoint(point),2)==h,"Only the fixture can be invoked");
                })),"Missing button pattern");
                await Task.Delay(180);
                Check(called,"Button not invoked");
                File.AppendAllText("overlay.log","; UI Automation button passed.");
            }
        }catch(Exception ex){File.WriteAllText("overlay.log",ex.ToString());Environment.ExitCode=1;}
        finally{HidePointer();test.Close();window.Close();}
    }
}
