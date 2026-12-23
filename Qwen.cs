using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;

sealed class Qwen : IDisposable {
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16000000};
    Process process;
    StreamWriter writer;
    volatile string lastError="";
    readonly System.Threading.SemaphoreSlim gate=new System.Threading.SemaphoreSlim(1,1);
    bool disposed;
    public int Pid {get;private set;}
    public int Weights {get;private set;}
    public int Vram {get;private set;}
    public double Seconds {get;private set;}
    public bool Loaded {get;private set;}
    async Task<Dictionary<string,object>> Read(){
        var read=process.StandardOutput.ReadLineAsync();
        if(await Task.WhenAny(read,Task.Delay(180000))!=read)throw new TimeoutException("Qwen took over 3 minutes. Try a shorter request.");
        string line=await read;
        if(line==null)throw new Exception("Qwen exited. "+lastError);
        return json.Deserialize<Dictionary<string,object>>(line);
    }
    public async Task<string> Ask(string text,string screen,bool plan=false,bool teach=false,Func<bool> valid=null){
        await gate.WaitAsync();
        try{
            if(disposed || (valid!=null && !valid()))throw new OperationCanceledException();
            try{return await Exchange(text,screen,plan,teach);}
            catch{Disconnect();throw;}
        }finally{gate.Release();}
    }
    async Task<string> Exchange(string text,string screen,bool plan,bool teach){
        if(!Loaded){
            var root=Environment.GetEnvironmentVariable("GUIDE_COMFY")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI");
            var python=Path.Combine(root,@".venv\Scripts\python.exe");
            if(!File.Exists(python))throw new Exception("ComfyUI Python missing. Set GUIDE_COMFY to the folder containing .venv.");
            var dir=AppDomain.CurrentDomain.BaseDirectory;
            var psi=new ProcessStartInfo(python,"-B -u worker.py"){
                WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            process=Process.Start(psi);
            process.ErrorDataReceived+=(s,e)=>{if(!String.IsNullOrWhiteSpace(e.Data))lastError=e.Data;};
            process.BeginErrorReadLine();
            writer=new StreamWriter(process.StandardInput.BaseStream,new UTF8Encoding(false)){AutoFlush=true};
            if(!(await Read()).ContainsKey("ready"))throw new Exception("Unexpected ComfyUI startup response.");

        }
        await writer.WriteLineAsync(json.Serialize(new {text=text,screen=screen,plan=plan,teach=teach}));
        var response=await Read();
        Loaded=true;
        Weights=Convert.ToInt32(response["weights"]);
        Pid=Convert.ToInt32(response["pid"]);
        Vram=Convert.ToInt32(response["vram"]);
        Seconds=Convert.ToDouble(response["seconds"]);
        return ((string)response["answer"]).Trim();
    }
    public void Dispose(){disposed=true;Disconnect();}
    void Disconnect(){
        if(process==null)return;
        try { process.StandardInput.Close(); } catch(IOException){}
        process.Dispose();
        process=null;Loaded=false;
    }
}
