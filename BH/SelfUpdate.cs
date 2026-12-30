using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BH;

// No plugin installation or game discovery is reachable from the transfer worker.
internal static class SelfUpdate
{
    internal const string Repo = "AFisoW/GobbyLab-Plugin-Updater";
    const string App = "GobbyLab.Plugin.Updater";
    const string FileName = App + ".exe";
    const int Limit = 4194304;
    static string Exe => Assembly.GetExecutingAssembly().Location;
    static string Dir => Path.GetDirectoryName(Exe);
    static string Target => Path.Combine(Dir,FileName);
    static string Prefix(string id) => Path.Combine(Dir, App+"."+id);
    static bool Same(string a,string b) => string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    static string Event(string id) => @"Local\GobbyLab.Update."+id;
    static bool Token(string id) => Regex.IsMatch(id,@"\A[a-f0-9]{32}\z");
    internal static bool Restarting(string[] a) => a.Length==2 && a[0]=="--updated" && Token(a[1]);
    static void Check(bool valid) => Stop.Require(valid,"Updater package or handoff failed validation.");

    internal static Version Candidate(Release r,Version installed)
    {
        Check(!r.draft && !r.prerelease && Regex.IsMatch(r.tag_name??"", @"\Av[0-9]+\.[0-9]+\.[0-9]+\z"));
        var v=Version.Parse(r.tag_name.Substring(1));
        Check("v"+v==r.tag_name);
        return v>new Version(installed.Major,installed.Minor,installed.Build)?v:null;
    }

    static byte[] Fetch(Release r,string name,long max)
    {
        var item=r.assets.Single(x=>x.name==name);
        var url="https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name;
        Check(item.browser_download_url==url && item.state=="uploaded" && item.size>0 && item.size<=max);
        using var response=GitHub.Open(url,true);
        using var input=response.GetResponseStream();
        using var data=new MemoryStream();
        Download.Copy(input,data,item.size,null);
        data.Position=0;
        Check(data.Length==item.size && item.digest=="sha256:"+Integrity.Hash(data));
        return data.ToArray();
    }

    internal static byte[] Verify(byte[] zip,byte[] signature,string modulus)
    {
        Check(zip.Length>0 && zip.Length<=Limit && signature.Length==384);
        using var rsa=RSA.Create();
        rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String(modulus),Exponent=new byte[]{1,0,1}});
        Check(rsa.KeySize==3072 && rsa.VerifyData(zip,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
        using var archive=new ZipArchive(new MemoryStream(zip,false),ZipArchiveMode.Read);
        Check(archive.Entries.Count<=16);
        var entry=archive.Entries.Single(x=>x.FullName.EndsWith(".exe",StringComparison.OrdinalIgnoreCase));
        Check(entry.FullName==FileName && entry.Length>0 && entry.Length<=Limit);
        using var data=new MemoryStream();
        using var input=entry.Open();
        Download.Copy(input,data,entry.Length,null);
        Check(data.Length==entry.Length);
        return data.ToArray();
    }

    static (Version Version,byte[] Bytes) Probe()
    {
        using var json=GitHub.Read("https://api.github.com/repos/"+Repo+"/releases/latest",false);
        var release=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(json);
        var v=Candidate(release,typeof(SelfUpdate).Assembly.GetName().Version);
        if(v==null)return (null,null);
        var zip=App+"-"+v+".zip";
        var sig=Fetch(release,zip+".sig",384);
        return (v,Verify(Fetch(release,zip,Limit),sig,ReleaseKey.Modulus));
    }

    static void Validate(string path,Version v)
    {
        var assembly=AssemblyName.GetAssemblyName(path);
        Check(assembly.Name==App && assembly.Version==new Version(v.Major,v.Minor,v.Build,0));
    }
    static Process Launch(string path,string args) =>
        Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=Dir});
    static void Remove(string path)
    {
        try{File.Delete(path);}catch(Exception e){Log.Write(e.Message);}
    }

    internal static bool BeforeWindow(string[] args,bool shift)
    {
        if(args.Length!=0 || shift || !Same(Exe,Target))return false;
        // An elevated process must never execute a download from a user-writable folder.
        using(var user=System.Security.Principal.WindowsIdentity.GetCurrent())
            if(new System.Security.Principal.WindowsPrincipal(user).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))
            {Log.Write("Skipping self-update in elevated session.");return false;}
        string stage=null;
        try
        {
            // An expired probe can only produce bytes in memory, never touch the installation.
            var task=Task.Run(Probe);
            if(!task.Wait(5000)){Log.Write("Self-update timed out. Continuing.");return false;}
            var (version,bytes)=task.Result;
            if(version==null){Log.Write("Updater is current.");return false;}
            var id=Guid.NewGuid().ToString("N");
            string candidate=Prefix(id)+".exe";
            using(var output=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {stage=candidate;output.Write(bytes,0,bytes.Length);output.Flush(true);}
            using var guard=File.OpenRead(stage);
            using var expected=new MemoryStream(bytes,false);
            Check(Integrity.Hash(guard)==Integrity.Hash(expected));
            Validate(stage,version);
            using var ack=new EventWaitHandle(false,EventResetMode.AutoReset,Event(id),out bool fresh);
            Check(fresh);
            using var helper=Launch(stage,"--apply-self "+id+" "+Process.GetCurrentProcess().Id);
            if(!ack.WaitOne(5000)){Log.Write("Helper did not signal readiness.");return false;}
            stage=null;
            return true;
        }
        catch(Exception e){Log.Write("Self-update skipped: "+e.GetBaseException().Message);return false;}
        finally{if(stage!=null)Remove(stage);}
    }

    internal static bool IsHelper(string[] a)
    {
        if(a.Length==0 || a[0]!="--apply-self")return false;
        try
        {
            using(var user=System.Security.Principal.WindowsIdentity.GetCurrent())
                Check(!new System.Security.Principal.WindowsPrincipal(user).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator));
            Check(a.Length==3 && Token(a[1]) && Same(Exe,Prefix(a[1])+".exe"));
            using var parent=Process.GetProcessById(int.Parse(a[2]));
            Check(Same(parent.MainModule.FileName,Target));
            var old=Integrity.Hash(Target);
            var prior=AssemblyName.GetAssemblyName(Target);
            Check(prior.Name==App && prior.Version<typeof(SelfUpdate).Assembly.GetName().Version);
            using(var ack=EventWaitHandle.OpenExisting(Event(a[1]))){ack.Set();}
            if(!parent.WaitForExit(10000))return true;
            Apply(a[1],old);
        }
        catch(Exception e){Log.Write("Self-update helper: "+e.Message);}
        return true;
    }

    static void Apply(string id,string old)
    {
        string tmp=Prefix(id)+".tmp",backup=Prefix(id)+".bak";
        bool replaced=false;
        try
        {
            File.Copy(Exe,tmp,false);
            var hash=Integrity.Hash(Exe);
            Check(Integrity.Hash(tmp)==hash && Integrity.Hash(Target)==old);
            File.Replace(tmp,Target,backup);
            replaced=true;
            Check(Integrity.Hash(backup)==old);
            using var guard=File.OpenRead(Target);
            Check(Integrity.Hash(guard)==hash);
            using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Event(id)+".ready",out bool fresh);
            Check(fresh);
            using var next=Launch(Target,"--updated "+id);
            for(int i=0;i<150;i++){
                if(ready.WaitOne(100)){Log.Write("Self-update startup confirmed.");Remove(backup);return;}
                if(next.HasExited)throw new Stop("New updater exited before showing its window.");
            }
            // Never terminate a slow application or replace its executable while it is running.
            Log.Write("Startup not confirmed. Backup retained at "+backup);
        }
        catch(Exception e)
        {
            Log.Write("Self-update failed: "+e.Message);
            if(File.Exists(backup) && Integrity.Hash(backup)==old)
            {
                if(!File.Exists(Target)) File.Move(backup,Target);
                else if(replaced && Integrity.Hash(Target)==Integrity.Hash(Exe)) File.Replace(backup,Target,null);
            }
            if(Integrity.Hash(Target)==old)Launch(Target,"--skip-self")?.Dispose();
        }
        finally{Remove(tmp);}
    }

    internal static void Ready(string[] args)
    {
        if(!Restarting(args))return;
        try{
            using var ready=EventWaitHandle.OpenExisting(Event(args[1])+".ready");
            ready.Set();
            string path=Prefix(args[1])+".exe";
            Task.Run(()=>{
                for(int i=0;i<30 && File.Exists(path);i++){
                    Thread.Sleep(200);
                    try{if(Integrity.Hash(path)==Integrity.Hash(Exe))File.Delete(path);}catch(IOException){}
                }
            });
        }catch(Exception e){Log.Write(e.Message);}
    }
}
