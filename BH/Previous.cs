using System;
using System.IO;
namespace BH;

// One slot per existing installation, shared with the automatic rollback code.
internal sealed class Previous
{
    public readonly Version Version;
    public readonly string Hash;
    readonly string file;
    Previous(string path,Version version,string hash){file=path;Version=version;Hash=hash;}

    static string Slot(Installed local) => Path.Combine(Log.Home,"Backups",Integrity.Id(local.PathName).Substring(0,24),"previous.bak");

    static void CheckPath(string path)
    {
        for(var d=new DirectoryInfo(Path.GetDirectoryName(path));d!=null;d=d.Parent) Game.Safe(d.FullName);
        if(File.Exists(path)) Game.Safe(path);
    }

    // Only metadata is added. A restore never updates this receipt or the backup.
    internal static void Record(Installed old,string installedHash)
    {
        string path=Slot(old)+".sha256";
        try{
            CheckPath(path);
            string tmp=path+"."+Guid.NewGuid().ToString("N");
            try{
                using(var writer=new StreamWriter(new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)))
                    writer.WriteLine(old.Hash+" "+installedHash);
                if(File.Exists(path)) File.Replace(tmp,path,null);
                else File.Move(tmp,path);
            }finally{File.Delete(tmp);}
        }catch(Exception e){Log.Write("Backup receipt unavailable: "+e.Message);}
    }

    // Older releases stored the two digests in the update log, not in a sidecar.
    static bool Legacy(string file,Installed local,string hash)
    {
        string last=null;
        bool waiting=false,matched=false,reading=false;
        foreach(string log in new[]{Log.Name+".old",Log.Name}){
            if(!File.Exists(log))continue;
            Game.Safe(log);
            foreach(string line in File.ReadLines(log)){
                int split=line.IndexOf("  ",StringComparison.Ordinal);
                if(split<0)continue;
                string msg=line.Substring(split+2);
                if(msg.StartsWith("Checked ",StringComparison.Ordinal))
                    reading=msg.StartsWith("Checked "+local.PathName+" version ",StringComparison.OrdinalIgnoreCase);
                if(msg.StartsWith("Installed DLL SHA-256=",StringComparison.Ordinal) && reading)
                    last=msg.Substring("Installed DLL SHA-256=".Length);
                if(msg.StartsWith("Backup verified ",StringComparison.Ordinal)){
                    waiting=msg.Equals("Backup verified "+file,StringComparison.OrdinalIgnoreCase);
                    if(waiting){matched=false;waiting=last==hash;}
                }
                if(msg.StartsWith("Installation failed",StringComparison.Ordinal))waiting=false;
                if(waiting && msg.StartsWith("Installed and verified SHA-256=",StringComparison.Ordinal)){
                    matched=msg=="Installed and verified SHA-256="+local.Hash;
                    waiting=false;
                }
            }
        }
        return matched;
    }

    internal static Previous Find(Installed local)
    {
        if(local==null)return null;
        try{
            string file=Slot(local);
            if(!File.Exists(file))return null;
            CheckPath(file);
            using var guard=File.OpenRead(file);
            var v=Game.Read(file,local.Target);
            if(Game.Compare(v,local.Version)>=0)return null;
            string hash=Integrity.Hash(guard);
            string receipt=file+".sha256";
            if(File.Exists(receipt)){
                Game.Safe(receipt);
                if(File.ReadAllText(receipt).Trim()!=hash+" "+local.Hash)return null;
            }else if(!Legacy(file,local,hash))return null;
            return new Previous(file,v,hash);
        }catch(Exception e){Log.Write("Backup unavailable: "+e.Message);return null;}
    }

    internal static void Restore(Installed local,Previous confirmed,Func<bool> active)
    {
        void Ready(){
            Stop.Require(!active(),"Close Easy Red 2 and try again.");
            var now=new Installed(local.Root,local.Target);
            Stop.Require(now.PathName==local.PathName && now.Hash==local.Hash,"Installation changed. Check again.");
            var saved=Find(now);
            Stop.Require(saved!=null && saved.Hash==confirmed.Hash && saved.Version==confirmed.Version,"Backup changed. Check again.");
            Stop.Require(!Log.Failed,"Log unavailable. Restore stopped.");
        }
        Ready();
        string dest=local.PathName,tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.Copy(confirmed.file,tmp);
            Game.Safe(tmp);
            Stop.Require(Integrity.Hash(tmp)==confirmed.Hash && Game.Read(tmp,local.Target)==confirmed.Version,"Backup copy verification failed.");
            Ready();
            File.Replace(tmp,dest,null);
            Stop.Require(Integrity.Hash(dest)==confirmed.Hash && Game.Read(dest,local.Target)==confirmed.Version,"Restore verification failed. Check the installation before playing.");
            Log.Write("Manual restore verified "+local.Target.Name+" "+confirmed.Version);
        }finally{File.Delete(tmp);}
    }
}
