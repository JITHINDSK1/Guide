using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows;
using System.Text.RegularExpressions;
using System.Linq;

partial class Guide {
    [StructLayout(LayoutKind.Sequential)] struct XY {public int x,y;}
    [StructLayout(LayoutKind.Sequential)] struct KeyPacket {
        public ushort key,scan; public uint flags,time; public UIntPtr extra;
    }
    [StructLayout(LayoutKind.Sequential)] struct MousePacket {
        public int x,y; public uint data,flags,time; public UIntPtr extra;
    }
    [StructLayout(LayoutKind.Explicit)] struct Payload {
        [FieldOffset(0)] public KeyPacket key;
        [FieldOffset(0)] public MousePacket mouse;
    }
    [StructLayout(LayoutKind.Sequential)] struct Packet {public uint type; public Payload data;}
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Packet[] items,int size);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out XY pos);

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(XY point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flag);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    static void SendPair(Packet down,Packet up){
        if(SendInput(2,new[]{down,up},Marshal.SizeOf(typeof(Packet)))!=2)
            throw new Exception("Windows blocked input.");
    }
    static string AppName(IntPtr h){
        int pid; GetWindowThreadProcessId(h,out pid);
        using(var p=Process.GetProcessById(pid))return p.ProcessName;
    }
    static bool SetCursorPos(int x,int y){
        int left=GetSystemMetrics(76),top=GetSystemMetrics(77),w=GetSystemMetrics(78),height=GetSystemMetrics(79);
        if(x<left || y<top || x>=left+w || y>=top+height)return false;
        var packet=new Packet();
        packet.data.mouse.flags=0xC001;
        packet.data.mouse.x=(int)(((long)(x-left)*65536+32768)/w);
        packet.data.mouse.y=(int)(((long)(y-top)*65536+32768)/height);
        return SendInput(1,new[]{packet},Marshal.SizeOf(typeof(Packet)))==1;
    }
    static async Task Glide(IntPtr h,XY to,bool click,int run,Guide owner){
        Guard(h);
        XY from;GetCursorPos(out from);
        XY last=from;
        for(int i=1;i<=22 && !last.Equals(to);i++){
            await Task.Delay(12);
            owner.CheckRun(run); Guard(h); Unmoved(last);
            double t=i/22.0; t=t*t*(3-2*t);
            var origin=last;
            last=new XY{x=from.x+(int)Math.Round((to.x-from.x)*t),y=from.y+(int)Math.Round((to.y-from.y)*t)};
            if(!SetCursorPos(last.x,last.y))throw new Exception("Windows rejected mouse input.");
            for(int retry=0;retry<12;retry++){
                XY actual;
                if(!GetCursorPos(out actual))throw new Exception("Cursor unavailable");
                if(Math.Abs(actual.x-last.x)<=2 && Math.Abs(actual.y-last.y)<=2)break;
                Unmoved(origin);
                if(retry==11)throw new Exception("Windows did not deliver the pointer move.");
                await Task.Delay(6); owner.CheckRun(run);Guard(h);
            }
        }
        await Task.Delay(28);
        owner.CheckRun(run);Guard(h);Unmoved(to);
        if(!click)return;
        await Task.Delay(70);
        owner.CheckRun(run); Guard(h); Unmoved(to);
        if(GetAncestor(WindowFromPoint(to),2)!=h)throw new Exception("Target covered. Move Guide or the covering window.");
        var down=new Packet();down.data.mouse.flags=2;
        var up=down;up.data.mouse.flags=4;
        SendPair(down,up);
    }
    static void Guard(IntPtr target){
        if(target==IntPtr.Zero || GetForegroundWindow()!=target || GetAsyncKeyState(27)<0 ||
            GetAsyncKeyState(1)<0 || GetAsyncKeyState(17)<0 || GetAsyncKeyState(18)<0 || GetAsyncKeyState(91)<0)
            throw new OperationCanceledException(GetForegroundWindow()!=target?"Stopped · focus changed":"Stopped · key or mouse pressed");
    }
    static void Unmoved(XY expected){
        XY p; GetCursorPos(out p);
        if(Math.Abs(p.x-expected.x)>3 || Math.Abs(p.y-expected.y)>3)
            throw new OperationCanceledException("Stopped · mouse takeover");
    }
    void CheckRun(int run){
        if(run!=generation)throw new OperationCanceledException();
    }
    static AutomationElement Editor(IntPtr h){
        var e=AutomationElement.FocusedElement;
        int pid; GetWindowThreadProcessId(h,out pid);
        if(e==null || e.Current.ProcessId!=pid || e.Current.IsPassword ||
            (e.Current.ControlType!=ControlType.Edit && e.Current.ControlType!=ControlType.Document))
            throw new Exception("Select an editable text field first.");
        object pattern;
        if(e.TryGetCurrentPattern(ValuePattern.Pattern,out pattern) && ((ValuePattern)pattern).Current.IsReadOnly)
            throw new Exception("Field is read-only.");
        return e;
    }
    async Task TypeLiteral(IntPtr h,string text,int run,bool search){
        if(String.IsNullOrWhiteSpace(text)||text.Any(Char.IsControl))throw new Exception("Use one line of plain text.");
        Guard(h);
        var field=await Task.Run(()=>Editor(h));
        if(search){
            if(!SearchField(field))throw new Exception("Search field changed. Nothing typed.");
            object value;
            if(field.TryGetCurrentPattern(ValuePattern.Pattern,out value) && !String.IsNullOrEmpty(((ValuePattern)value).Current.Value))
                throw new Exception("Clear Telegram search first.");
        }
        XY pos;GetCursorPos(out pos);
        for(int i=0;i<text.Length;i++){
            if(!await Task.Run(()=>Automation.Compare(field,Editor(h))))
                throw new Exception("Typing stopped · field changed");
            CheckRun(run);Guard(h);Unmoved(pos);
            var down=new Packet{type=1};down.data.key.scan=text[i];down.data.key.flags=4;
            var up=down;up.data.key.flags=6;
            SendPair(down,up);
            await Task.Delay(22);
        }
    }
    static bool SearchField(AutomationElement e){
        return e.Current.ControlType==ControlType.Edit && !e.Current.IsPassword &&
            Regex.IsMatch(e.Current.Name??"",@"\b(search|find)\b",RegexOptions.IgnoreCase);
    }
    static XY Center(AutomationElement e){
        var r=e.Current.BoundingRectangle;
        if(r.IsEmpty||r.Width<2||r.Height<2||e.Current.IsOffscreen)throw new Exception("Control is off screen.");
        return new XY{x=(int)(r.X+r.Width/2),y=(int)(r.Y+r.Height/2)};
    }
    static XY Locate(IntPtr h,string label,bool search,bool telegram){
        var root=AutomationElement.FromHandle(h);
        if(telegram){
            if(AppName(h)!="brave")throw new Exception("Waiting for Brave");
            var doc=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
            object url;
            if(doc==null || !doc.TryGetCurrentPattern(ValuePattern.Pattern,out url) ||
                !Regex.IsMatch(((ValuePattern)url).Current.Value??"",@"^https://web\.telegram\.org/",RegexOptions.IgnoreCase))
                throw new Exception("Waiting for Telegram Web in Brave");
            root=doc;
        }
        System.Windows.Automation.Condition filter=search?new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit):
            new PropertyCondition(AutomationElement.NameProperty,label,PropertyConditionFlags.IgnoreCase);
        var all=root.FindAll(TreeScope.Descendants,filter);
        var points=all.Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen && e.Current.IsEnabled &&
            !e.Current.BoundingRectangle.IsEmpty && (!search || SearchField(e)) &&
            (!telegram || search || e.Current.ControlType!=ControlType.Edit)).Select(Center).Distinct().Take(2).ToList();
        if(points.Count!=1)throw new Exception(points.Count==0?"No visible match. Check sign-in or try /do.":"Multiple matches. Choose one manually.");
        return points[0];
    }
    static string TelegramRequest(string text){
        var m=Regex.Match(text,@"^(?:please )?(?:open|launch|start|go to) (?:the )?telegram(?: web)?(?: (?:on|in|using) brave)?(?:\s*(?:and |then |, )?(?:open|find|search for|go to) (?:the )?(?:group |chat )?(.+?))?(?: (?:in|on|using) brave)?[.!]?$",RegexOptions.IgnoreCase);
        if(!m.Success)m=Regex.Match(text,@"^open (?:the )?(?:group |chat )?(.+?) (?:on|in) telegram(?: web)?(?: (?:in|on|using) brave)?[.!]?$",RegexOptions.IgnoreCase);
        if(!m.Success)m=Regex.Match(text,@"^/telegram(?: (.+))?$",RegexOptions.IgnoreCase);
        return m.Success?m.Groups[1].Value.Trim().Trim('"'):null;
    }
    static string Brave(){
        foreach(var folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolder.ProgramFilesX86}){
            string file=System.IO.Path.Combine(Environment.GetFolderPath(folder),@"BraveSoftware\Brave-Browser\Application\brave.exe");
            if(System.IO.File.Exists(file))return file;
        }
        throw new Exception("Brave installation not found.");
    }
    async Task<XY> WaitForControl(IntPtr h,string label,bool search,int run){
        for(int i=0;;i++){
            CheckRun(run); Guard(h);
            try{return await Task.Run(()=>Locate(h,label,search,true));}
            catch(Exception){if(i>=14)throw;}
            await Task.Delay(380);
        }
    }
    async Task<string> Telegram(string name,int run){
        Process.Start(new ProcessStartInfo(Brave(),"https://web.telegram.org/k/"){UseShellExecute=false});
        if(name.Length==0)return "Requested Telegram Web in Brave";
        await Task.Delay(650);
        CheckRun(run);
        IntPtr h=GetForegroundWindow();
        for(int i=0;i<28 && AppName(h)!="brave";i++){
            await Task.Delay(250);CheckRun(run);h=GetForegroundWindow();
        }
        CheckRun(run);
        if(AppName(h)!="brave")throw new Exception("Bring Brave to the front and retry.");
        Show("Finding Telegram search…");
        var p=await WaitForControl(h,"",true,run);
        CheckRun(run);
        await PointTo(p,"Telegram search",run);
        if(!await ActivateAt(h,p,run,true))await ManualPoint(h,p,"Click Search, then choose Next.",run);
        HidePointer();
        await Task.Delay(250);
        CheckRun(run);
        await TypeLiteral(h,name,run,true);
        await Task.Delay(1000);
        CheckRun(run);
        Show("Checking matching chats…");
        p=await WaitForControl(h,name,false,run);
        CheckRun(run);
        await PointTo(p,"Open "+name,run);
        if(!await ActivateAt(h,p,run))await ManualPoint(h,p,"Open this chat, then choose Next.",run);
        return "Selected "+name;
    }
    IntPtr previous;
    bool controlling;
    TaskCompletionSource<bool> approval;
    void StopControl(){
        HidePointer();
        if(approval!=null)approval.TrySetCanceled();
        Btn("Confirm").Content="Open";
        approval=null;
        if(controlling)UnregisterHotKey(handle,2);
        controlling=false;
    }
    static string NormalizeMotion(string text){
        text=Regex.Replace(text,@"^(?:please\s+)?(?:can you\s+)?move\s+(?:the\s+|your\s+|my\s+)?(?:mouse|cursor|pointer)(?:\s+to)?\s*","Move to ",RegexOptions.IgnoreCase);
        return Regex.Replace(text,@"^move to (?:the )?(?:center|centre|middle)(?: of (?:the )?screen)?[.!]?$","Move to "+(GetSystemMetrics(0)/2)+", "+(GetSystemMetrics(1)/2),RegexOptions.IgnoreCase);
    }
    static bool IsDesktop(string text){
        string app,query;
        return ParseLaunch(text,out app,out query) || TelegramRequest(text)!=null || Regex.IsMatch(text,@"^(?:/drive |/do |/guide |show me how to |point to |(?:click|type|move to|move mouse to|move cursor to) .+|open brave$)",RegexOptions.IgnoreCase);
    }
    async Task Desktop(string text,int run){
        if(!RegisterHotKey(handle,2,0x4000,27))throw new Exception("Can't reserve Esc. Close conflicting shortcuts.");
        controlling=true;
        Show("Controlling · Esc stops");
        string result;
        try{
            var motion=Regex.Match(text,@"^move to \(?(\d+)[, ]+(\d+)\)?[.!]?$",RegexOptions.IgnoreCase);
            var tg=TelegramRequest(text);
            string app,query;
            if(ParseLaunch(text,out app,out query))result=await OpenFromSearch(app,query,run);
            else if(motion.Success){
                var dest=new XY{x=int.Parse(motion.Groups[1].Value),y=int.Parse(motion.Groups[2].Value)};
                if(dest.x>=GetSystemMetrics(0)||dest.y>=GetSystemMetrics(1))throw new Exception("Outside primary screen.");
                var focus=GetForegroundWindow();
                await Task.Delay(180);
                CheckRun(run);
                await Glide(focus,dest,false,run,this);
                result="Mouse moved to "+dest.x+", "+dest.y;
            }else if(tg!=null)result=await Telegram(tg,run);
            else{
                var h=previous;
                if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || GetWindowTextLength(h)==0)
                    throw new Exception("Focus an app, then press Ctrl + Alt + G.");
                if(h==IntPtr.Zero || h==handle || !SetForegroundWindow(h))throw new Exception("Focus the target app, then summon Guide.");
                await Task.Delay(300); CheckRun(run);Guard(h);
                if(text.StartsWith("/drive ",StringComparison.OrdinalIgnoreCase))result=await Plan(h,text.Substring(7),run,false,true);
                else if(text.StartsWith("/do ",StringComparison.OrdinalIgnoreCase))result=await Plan(h,text.Substring(4),run);
                else if(text.StartsWith("/guide ",StringComparison.OrdinalIgnoreCase) || text.StartsWith("show me how to ",StringComparison.OrdinalIgnoreCase))
                    result=await Plan(h,Regex.Replace(text,@"^(?:/guide |show me how to )","",RegexOptions.IgnoreCase),run,true);
                else if(text.StartsWith("type ",StringComparison.OrdinalIgnoreCase)){
                    await TypeLiteral(h,text.Substring(5),run,false);
                    result="Typed in "+AppName(h);
                }else{
                    var label=Regex.Replace(text,@"^(?:click|point to|move(?: mouse| cursor)? to)\s+","",RegexOptions.IgnoreCase).Trim('"');
                    var match=Regex.Match(label,@"^(\d+)[, ]+(\d+)$");
                    XY p;
                    if(match.Success){
                        p=new XY{x=int.Parse(match.Groups[1].Value),y=int.Parse(match.Groups[2].Value)};
                        if(p.x>=GetSystemMetrics(0)||p.y>=GetSystemMetrics(1))throw new Exception("Outside primary screen.");
                    }else p=await Task.Run(()=>Locate(h,label,false,false));
                    CheckRun(run);
                    bool click=text.StartsWith("click ",StringComparison.OrdinalIgnoreCase);
                    if(!click && text.StartsWith("move ",StringComparison.OrdinalIgnoreCase)){
                        await Glide(h,p,false,run,this);
                        result="Mouse moved to "+label;
                    }else if(!click){
                        await PointTo(p,"Here · "+label,run);
                        await WaitForUser("Guide pointer · Esc hides","Done",run);
                        result="Pointer hidden";
                    }else{
                        await Glide(h,p,true,run,this);
                        result="Clicked "+label;
                    }
                }
            }
        }finally{if(generation==run)StopControl();}
        CheckRun(run);active=false;Show(result);
    }

    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);

    async Task<string> Plan(IntPtr h,string goal,int run,bool teach=false,bool drive=false,string remaining=null){
        if(worker==null)worker=new Qwen();
        string history="";
        for(int i=0;i<6;i++){
            CheckRun(run);Guard(h);
            Show(remaining==null?"Looking at "+AppName(h)+" · Esc stops":"Planning step "+(i+1)+" · "+remaining);
            window.Opacity=0;
            string frame;
            try{
                await Task.Delay(140);
                CheckRun(run);Guard(h);
                frame=Capture();
            }finally{window.Opacity=1;}
            var step=await worker.Ask("Goal: "+goal+"\nPrevious steps: "+history,frame,true,teach,()=>run==generation);
            CheckRun(run);Guard(h);
            var click=Regex.Match(step,@"^CLICK (\d{1,4})[ ,]+(\d{1,4})(?:\s+(.+))?$");
            if(remaining!=null && step.StartsWith("TYPE ",StringComparison.Ordinal))return "Paused. Complete any sign-in yourself before continuing.";
            bool type=step.StartsWith("TYPE ",StringComparison.Ordinal);
            if(!click.Success && !type)return step.Length==0?"No action found.":step;
            XY point=new XY();
            if(click.Success){
                int x=int.Parse(click.Groups[1].Value), y=int.Parse(click.Groups[2].Value);
                if(x>1000||y>1000)throw new Exception("Invalid target.");
                point.x=(int)Math.Round(x*(GetSystemMetrics(0)-1)/1000.0);
                point.y=(int)Math.Round(y*(GetSystemMetrics(1)-1)/1000.0);
            }
            if(teach){
                if(type){
                    string instruction="Type: "+step.Substring(5);
                    await WaitForUser(instruction,"Next",run);
                    if(!SetForegroundWindow(h))throw new Exception("Target lost focus.");
                }else{
                    string tip=click.Groups[3].Value.Trim();
                    await ManualPoint(h,point,tip.Length>0?tip:"Click here, then choose Next.",run);
                }
            }else{
                if(!type)await PointTo(point,drive?"Real mouse click · approve in Guide":"Suggested click · review in Guide",run);
                await WaitForUser(type?"Type in "+AppName(h)+"?\n"+step.Substring(5):"Select marked control in "+AppName(h)+"?",type?"Type":"Click",run);
                if(!SetForegroundWindow(h))throw new Exception("Target lost focus.");
                await Task.Delay(250);CheckRun(run);Guard(h);
                if(type)await TypeLiteral(h,step.Substring(5),run,false);
                else if(drive){HidePointer();await Glide(h,point,true,run,this);}
                else if(!await ActivateAt(h,point,run))
                    await ManualPoint(h,point,"Click here, then choose Next.",run);
                HidePointer();
            }
            history+=step+"\n";
            await Task.Delay(650);
        }
        return "Stopped after six steps. Check the result.";
    }
}
