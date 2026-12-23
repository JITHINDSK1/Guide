using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.IO;
partial class Guide {
    static void Chord(int key,int modifier=0){
        var press=new Packet{type=1};press.data.key.key=(ushort)key;
        var release=press;release.data.key.flags=2;
        if(modifier==0){SendPair(press,release);return;}
        var mod=new Packet{type=1};mod.data.key.key=(ushort)modifier;
        var up=mod;up.data.key.flags=2;
        if(SendInput(4,new[]{mod,press,release,up},Marshal.SizeOf(typeof(Packet)))!=4)
            throw new Exception("Windows blocked shortcut.");
    }
    static string Front(){
        try{return AppName(GetForegroundWindow()).ToLowerInvariant();}catch{return "";}
    }
    static bool Searching(){
        return Regex.IsMatch(Front(),"^(searchhost|searchapp|searchui|startmenuexperiencehost)$");
    }
    async Task<IntPtr> SearchWindows(string name,int run){
        await Task.Delay(250);CheckRun(run);
        if(!Searching()){
            Guard(GetForegroundWindow());Chord(0x53,0x5B);
        }
        for(int i=0;!Searching() && i<30;i++){await Task.Delay(100);CheckRun(run);}
        if(!Searching())throw new Exception("Windows Search did not open.");
        var h=GetForegroundWindow();
        await Task.Delay(450); CheckRun(run);Guard(h);
        if(!await Task.Run(()=>IsSearchBox(AutomationElement.FocusedElement)))throw new Exception("Windows Search isn't ready. Try again.");
        CheckRun(run);Guard(h);Chord(65,17);
        await Task.Delay(80);
        foreach(char c in name){
            CheckRun(run);Guard(h);
            if(!await Task.Run(()=>IsSearchBox(AutomationElement.FocusedElement)))throw new Exception("Search field lost focus.");
            CheckRun(run);Guard(h);
            var down=new Packet{type=1};down.data.key.scan=c;down.data.key.flags=4;
            var up=down;up.data.key.flags=6;SendPair(down,up);
            await Task.Delay(45);
        }
        return h;
    }

    async Task CloseSearch(int run){
        if(Searching()){
            SetForegroundWindow(handle);
            await Task.Delay(150);CheckRun(run);
            if(Searching()){
                var pos=input.PointToScreen(new Point(input.ActualWidth/2,input.ActualHeight/2));
                var p=new XY{x=(int)pos.X,y=(int)pos.Y};
                if(GetAncestor(WindowFromPoint(p),2)==handle){
                    var start=GetForegroundWindow();
                    await Glide(start,p,false,run,this);
                    if(GetAncestor(WindowFromPoint(p),2)!=handle)throw new Exception("Guide is covered.");
                    Guard(start);Unmoved(p);
                    var down=new Packet();down.data.mouse.flags=2;
                    var up=down;up.data.mouse.flags=4;SendPair(down,up);
                    await Task.Delay(280);
                }
            }
        }
    }
    static string CleanName(string s){
        return s.Trim().Trim('"','\'',' ','.','!','?');
    }
    static bool ParseLaunch(string command,out string app,out string query){
        app=null;query=null;
        var text=Regex.Replace(command.Trim(),@"^(?:hey\s+guide[ ,]+)?(?:(?:can|could|would)\s+(?:you|u)\s+)?(?:please\s+)?","",RegexOptions.IgnoreCase);
        text=Regex.Replace(text,@"^search (?:on|in|using) brave (?:for )?","Brave search for ",RegexOptions.IgnoreCase);
        var m=Regex.Match(text,@"^(?:(?:open|launch|start|use|go to|run|bring up)\s+(?:up\s+)?(?:the\s+)?)?brave(?: browser)?(?:[ ,]+(?:(?:and|then|and then|and then please)\s+)?(?:do a |perform a )?(?:web )?(?:search up|search(?: the web)?(?: for)?|look up|google|find)\s+(.+))?[.!?]?$",RegexOptions.IgnoreCase);
        if(m.Success){
            app="Brave";
            if(m.Groups[1].Success)query=m.Groups[1].Value.Trim();
            return true;
        }
        m=Regex.Match(text,@"^(?:search(?: the web)?(?: for)?|look up|google)\s+(.+?)(?:\s+(?:in|on|using|with)\s+brave(?: browser)?)?$",RegexOptions.IgnoreCase);
        if(m.Success){app="Brave";query=m.Groups[1].Value.Trim();return true;}
        if(TelegramRequest(text)!=null)return false;
        m=Regex.Match(text,@"^(?:open|start|launch|run)\s+(?:up\s+)?(?:the\s+)?([\p{L}\d][\p{L}\d ._+#()'-]{0,65})[!?]?$",RegexOptions.IgnoreCase);
        if(!m.Success){
            if(Regex.IsMatch(text,@"^[\p{L}\d][\p{L}\d ._+#()-]{0,35}$") && Shortcut(text)!=null){
                app=text;return true;
            }
            return false;
        }
        app=CleanName(m.Groups[1].Value);
        return true;
    }
    static string Shortcut(string name){
        var paths=new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms};
        foreach(var folder in paths){
            var root=Environment.GetFolderPath(folder);
            if(!Directory.Exists(root))continue;
            var matches=Directory.EnumerateFiles(root,"*.lnk",SearchOption.AllDirectories)
                .Where(f=>String.Equals(Path.GetFileNameWithoutExtension(f),name,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if(matches.Length>1)throw new Exception("Multiple shortcuts for "+name+". Which app did you mean?");
            if(matches.Length==1)return matches[0];
        }
        return null;
    }
    static string ValueOf(AutomationElement e){
        object value;
        if(e!=null && e.TryGetCurrentPattern(ValuePattern.Pattern,out value))return ((ValuePattern)value).Current.Value??"";
        return "";
    }
    static bool IsSearchBox(AutomationElement e){
        return e!=null && e.Current.ControlType==ControlType.Edit && !e.Current.IsPassword &&
            (e.Current.AutomationId=="SearchTextBox" || SearchField(e));
    }
    static bool QueryMatches(IntPtr h,string name){
        var root=AutomationElement.FromHandle(h);
        var edit=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"SearchTextBox"));
        return ValueOf(edit).Trim().Equals(name,StringComparison.OrdinalIgnoreCase);
    }
    static bool IsAddress(AutomationElement e){
        return e.Current.ControlType==ControlType.Edit && !e.Current.IsPassword &&
            Regex.IsMatch(e.Current.Name+" "+e.Current.AutomationId,@"address|omnibox|location bar",RegexOptions.IgnoreCase);
    }
    async Task<string> OpenFromSearch(string name,string query,int run){
        var task=String.IsNullOrWhiteSpace(query)?null:SplitSearch(query);
        Show(task!=null && task.Next!=null?"Search: "+task.Terms+"\nNext: "+task.Next:"Windows Search · "+name);
        var h=await SearchWindows(name,run);
        await Task.Delay(620);CheckRun(run);Guard(h);
        var verified=await Task.Run(()=>QueryMatches(h,name));
        var shortcut=await Task.Run(()=>Shortcut(name));
        CheckRun(run);Guard(h);
        if(!verified)throw new Exception("Couldn't verify the Windows Search text. Try again.");
        if(shortcut==null){
            await CloseSearch(run);
            await Task.Delay(200);CheckRun(run);
            Summon();
            input.Text="Open ";input.CaretIndex=input.Text.Length;
            return "No exact Start Menu match for "+name+". Enter another app name.";
        }
        XY? match=await Task.Run<XY?>(()=>{
            var root=AutomationElement.FromHandle(h);
            var hits=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,name,PropertyConditionFlags.IgnoreCase))
              .Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen && e.Current.ControlType==ControlType.ListItem &&
                  Regex.IsMatch(e.Current.ItemStatus+" "+e.Current.HelpText,@"\bapp\b",RegexOptions.IgnoreCase)).Take(2).ToArray();
            return hits.Length==1?(XY?)Center(hits[0]):null;
        });
        CheckRun(run);Guard(h);
        if(match.HasValue){
            await PointTo(match.Value,"Open "+name,run);
            if(!await ActivateAt(h,match.Value,run))match=null;
            HidePointer();
        }
        if(!match.HasValue){
            CheckRun(run);Guard(h);
            await CloseSearch(run);
            await Task.Delay(220);CheckRun(run);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(shortcut){UseShellExecute=true});
        }
        if(!name.Equals("Brave",StringComparison.OrdinalIgnoreCase))return "Launched "+name+" from Start";
        Show("Waiting for Brave…");
        for(int i=0;i<60 && Front()!="brave";i++){
            await Task.Delay(180);CheckRun(run);
            if(i==7 && Front()!="brave"){
                var windows=System.Diagnostics.Process.GetProcessesByName("brave").Select(p=>p.MainWindowHandle).Where(p=>p!=IntPtr.Zero).ToArray();
                if(windows.Length==1)SetForegroundWindow(windows[0]);
            }
        }
        if(Front()!="brave")throw new Exception("Brave didn't come forward. Bring it into focus and retry.");
        if(String.IsNullOrWhiteSpace(query))return "Brave is open";
        var browser=GetForegroundWindow();
        var submitted=await WebSearch(browser,task.Terms,run);
        if(task.Next==null)return submitted;
        return await ContinueSearch(browser,task,run);
    }
    async Task<string> WebSearch(IntPtr browser,string query,int run){
        if(query.Any(Char.IsControl))throw new Exception("Use a one-line search.");
        await Task.Delay(450);CheckRun(run);Guard(browser);
        if(Front()!="brave")throw new Exception("Brave lost focus.");
        Show("Opening a new Brave tab…");
        Chord(84,17);
        await Task.Delay(650);CheckRun(run);Guard(browser);
        Chord(76,17);
        await Task.Delay(220);CheckRun(run);Guard(browser);
        var bar=await Task.Run(()=>Editor(browser));
        if(!IsAddress(bar))throw new Exception("Address bar unavailable. No search sent.");
        var target=Center(bar);
        await PointTo(target,"Search in Brave",run);
        CheckRun(run);Guard(browser);
        HidePointer();
        await Task.Run(()=>{
            CheckRun(run);Guard(browser);
            if(IsAddress(bar))bar.SetFocus();
        });
        CheckRun(run);Guard(browser);
        Chord(75,17);
        await Task.Delay(300);CheckRun(run);Guard(browser);
        var edit=await Task.Run(()=>Editor(browser));
        if(!IsAddress(edit))throw new Exception("Brave search bar not verified. Nothing typed.");
        CheckRun(run);Guard(browser);
        await TypeLiteral(browser,query,run,false);
        await Task.Delay(180);CheckRun(run);Guard(browser);
        var current=await Task.Run(()=>Editor(browser));
        string typed=ValueOf(current).TrimStart('?',' ');
        if(!IsAddress(current)||!typed.Equals(query,StringComparison.OrdinalIgnoreCase))
            throw new Exception("Check the search text in Brave. Press Enter if correct.");
        CheckRun(run);Guard(browser);
        Chord(13);
        return "Search submitted in Brave";
    }
}
