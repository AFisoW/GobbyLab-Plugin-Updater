// Exercise the actual Windows assembly without opening a window or loading game code.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

var app = Assembly.LoadFile(Path.GetFullPath(args[0]));
Type T(string name) => app.GetType("BH."+name,true);
object Call(string type,string method,params object[] p) =>
    T(type).GetMethod(method,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,p);
object Field(object o,string name) => o.GetType().GetField(name)?.GetValue(o) ?? o.GetType().GetProperty(name).GetValue(o);
int checks = 0;
void Check(bool ok,string label) {
    if(!ok) throw new Exception(label);
    Console.WriteLine($"PASS {++checks} {label}");
}
void Reject(Action a,string expected) {
    try { a(); } catch(TargetInvocationException ex) when(ex.GetBaseException().Message.Contains(expected)) {
        Check(true,"blocked: "+expected); return;
    }
    throw new Exception("Expected rejection: "+expected);
}
var root = Directory.CreateTempSubdirectory("gobby-tests-").FullName;
var home = Path.Combine(root,"logs");
var plugins = Path.Combine(root,"BepInEx","plugins");
var target = Path.Combine(plugins,"sub","EasyRed2HumanAI.dll");
var report = Delegate.CreateDelegate(T("Report"),typeof(Sink).GetMethod("Progress"));
var dir = "tests/metadata/";
async Task<byte[]> Asset(string id) {
    var meta = JsonDocument.Parse(File.ReadAllText(dir+id+".json")).RootElement;
    var file = meta.GetProperty("assets").EnumerateArray().Single(a=>a.GetProperty("name").GetString().EndsWith(".zip") && !a.GetProperty("name").GetString().Contains("with-BepInEx"));
    var url = file.GetProperty("browser_download_url").GetString();
    using var client = new HttpClient();
    var bytes = args.Length>1 ? File.ReadAllBytes(Path.Combine(args[1],id+".zip")) : await client.GetByteArrayAsync(url);
    Check("sha256:"+Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()==file.GetProperty("digest").GetString(),id+" fixture");
    return bytes;
}
byte[] Zip(params string[] names) {
    using var stream=new MemoryStream();
    using(var z=new ZipArchive(stream,ZipArchiveMode.Create,true))
        foreach(var n in names) { using var f=z.CreateEntry(n).Open(); f.WriteByte(42); }
    return stream.ToArray();
}
try {
    T("Log").GetField("Home").SetValue(null,home);
    Call("Log","Init");
    var components=(Array)T("Component").GetField("All",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
    Check((string)Call("Changelog","UpdaterUrl")=="https://github.com/AFisoW/GobbyLab-Plugin-Updater/releases/tag/v1.5.0","running updater release");
    string[] prefixes={"v","minimap-v","configurator-v","qol-v","ir-v","combatfeed-v"};
    for(int i=0;i<components.Length;i++){
        var c=components.GetValue(i);
        var r=Activator.CreateInstance(T("Release"));
        var repo=i==0?"sudravirodhin/easy-red-2-ai":"AFisoW/Easy-Red-2-Redux";
        r.GetType().GetField("Target",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(r,c);
        void Set(string key,object value)=>r.GetType().GetProperty(key).SetValue(r,value);
        string Url()=>(string)Call("Changelog","PluginUrl",c,r);
        Check(Call("Changelog","PluginUrl",c,null)==null,"no manifest or failed check "+i);
        foreach(var noteVersion in new[]{"1.3.21","12.34.56"}){
            r.GetType().GetField("Version").SetValue(r,Version.Parse(noteVersion));
            Set("tag_name",prefixes[i]+noteVersion);
            Check(Url()=="https://github.com/"+repo+"/releases/tag/"+prefixes[i]+noteVersion,"exact release "+i+" "+noteVersion);
        }
        Check(Call("Changelog","PluginUrl",components.GetValue((i+1)%components.Length),r)==null,"wrong component "+i);
        Set("draft",true); Check(Url()==null,"draft "+i);Set("draft",false);
        Set("prerelease",true);Check(Url()==null,"prerelease "+i);Set("prerelease",false);
        var rt=T("Window+Row");
        var row=Activator.CreateInstance(rt,true);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        rt.GetField("Remote",flags).SetValue(row,r);
        Check(!(bool)rt.GetProperty("CanInstall",flags).GetValue(row) && Url()!=null,"missing plugin is read-only "+i);
        foreach(string badTag in new[]{null,"https://invalid.example",prefixes[i]+"12.34.56/../badTag",prefixes[i]+"1.3.21"})
        { Set("tag_name",badTag);Check(Url()==null,"invalid or stale tag "+i); }
    }
    if(args.Length>3) {
        var control=components.GetValue(2);
        var bundle=Path.GetFullPath(args[3]);
        using var policyFile=File.OpenRead(Path.Combine(bundle,"configurator-manifest.json"));
        var policyObject=Call("Manifest","Parse",control,policyFile);
        using var dataFile=File.OpenRead(Path.Combine(bundle,"configurator.json"));
        var ccRelease=Call("Release","Parse",dataFile,control,policyObject);
        using var ccArchive=File.OpenRead(Path.Combine(bundle,"configurator.zip"));
        var actual=(byte[])Call("Download","Verify",ccArchive,ccRelease,report);
        var candidateDll=Path.Combine(root,"Redux.ModConfigurator.dll");
        File.WriteAllBytes(candidateDll,actual);
        Check((Version)Call("Game","Read",candidateDll,control)==new Version(0,6,12),"Redux Control Center 0.6.12 package");
    }
    var cc=components.GetValue(2);
    Check((string)T("Component").GetMethod("AssetName",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(cc,new object[]{"0.6.12"})=="Redux-Control-Center-v0.6.12.zip","new file name");
    var policy=File.ReadAllText(dir+"configurator-manifest.json");
    object ParsePolicy(string s)=>Call("Manifest","Parse",cc,new MemoryStream(Encoding.UTF8.GetBytes(s)));
    Check(ParsePolicy(policy.Replace("0.6.11","0.6.12").Replace("GobbyLab-Redux-Configurator","Redux-Control-Center"))!=null,"new CC manifest");
    Reject(()=>ParsePolicy(policy.Replace("0.6.11","0.6.12")),"Invalid or unpublished");
    Reject(()=>ParsePolicy(policy.Replace("GobbyLab-Redux-Configurator","Other")),"Invalid or unpublished");
    using(var key=RSA.Create(3072)){
        byte[] Sign(byte[] b)=>key.SignData(b,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var pub=Convert.ToBase64String(key.ExportParameters(false).Modulus);
        byte[] Inspect(byte[] b,byte[] sig,string k)=>(byte[])Call("SelfUpdate","Verify",b,sig,k);
        var pkg=Zip("GobbyLab.Plugin.Updater.exe","README.md");
        var sig=Sign(pkg);
        Check(Inspect(pkg,sig,pub).SequenceEqual(new byte[]{42}),"trusted signed ZIP");
        var altered=(byte[])pkg.Clone();altered[0]^=1;
        Reject(()=>Inspect(altered,sig,pub),"validation");
        Reject(()=>Inspect(pkg,new byte[0],pub),"validation");
        using var otherKey=RSA.Create(3072);
        Reject(()=>Inspect(pkg,sig,Convert.ToBase64String(otherKey.ExportParameters(false).Modulus)),"validation");
        foreach(var badZip in new[]{Zip("../GobbyLab.Plugin.Updater.exe"),Zip("wrong.exe"),Zip("GobbyLab.Plugin.Updater.exe","otherKey.exe")}){
            Reject(()=>Inspect(badZip,Sign(badZip),pub),"");
        }
        var rel=Activator.CreateInstance(T("Release"));
        object Candidate(string tag,bool draft=false,bool pre=false){
            foreach(var pair in new Dictionary<string,object>{{"tag_name",tag},{"draft",draft},{"prerelease",pre}})
                rel.GetType().GetProperty(pair.Key).SetValue(rel,pair.Value);
            return Call("SelfUpdate","Candidate",rel,new Version(1,5,0,0));
        }
        Check(Candidate("v1.5.0")==null,"same release");
        Check(Candidate("v1.1.0")==null,"no downgrade");
        Check((Version)Candidate("v1.5.1")==new Version(1,5,1),"new stable release");
        Reject(()=>Candidate("v1.5.0",true),"validation");
        Reject(()=>Candidate("v1.5.0",false,true),"validation");
        Reject(()=>Candidate("v1.03.0"),"validation");
        Reject(()=>Candidate("v2.0.0-rc"),"validation");
        Call("SelfUpdate","Validate",Path.GetFullPath(args[0]),new Version(1,5,0));
        Reject(()=>Call("SelfUpdate","Validate",Path.GetFullPath(args[0]),new Version(1,5,1)),"validation");
        Check(!(bool)Call("SelfUpdate","BeforeWindow",Array.Empty<string>(),true),"Shift bypass");
        Check(!(bool)Call("SelfUpdate","BeforeWindow",new[]{"--skip-self"},false),"no restart loop");
    }
    if(args.Length>1 && args[1]=="--live") {
        foreach(var c in components) {
            try {
                var current=Call("GitHub","Get",c);
                var payload=(byte[])Call("Download","Fetch",current,report);
                var temp=Path.Combine(root,"candidate.dll");
                File.WriteAllBytes(temp,payload);
                Check((Version)Call("Game","Read",temp,c)==(Version)Field(current,"Version"),"live "+current.GetType().GetProperty("tag_name").GetValue(current));
            } catch(Exception e) { Console.Error.WriteLine(e.GetBaseException().Message); Environment.ExitCode=1; }
        }
        return;
    }
    var bh=components.GetValue(0);
    object Parse(string json) => Call("Release","Parse",new MemoryStream(Encoding.UTF8.GetBytes(json)),bh,null);
    object Local() => Activator.CreateInstance(T("Installed"),root,bh);
    byte[] Verify(byte[] b,object r)=>(byte[])Call("Download","Verify",new MemoryStream(b),r,report);
    Reject(()=>Local(),"Easy Red 2.exe");
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    File.WriteAllText(Path.Combine(root,"Easy Red 2.exe"),"");
    File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(root,"BepInEx","core")).FullName,"BepInEx.Core.dll"),"");
    var other=Path.Combine(plugins,"untouched.cfg");
    File.WriteAllText(other,"keep");
    var metadata=File.ReadAllText(dir+"16.json");
    var release=Parse(metadata);
    var v=(Version)Field(release,"Version");
    Check(v==new Version(1,3,16),"stable release");
    Reject(()=>Parse(metadata.Replace("Plugin-Only","Other")),"exactly one");
    Reject(()=>Parse(metadata.Replace("sha256:","sha1:")),"complete SHA-256");
    Reject(()=>Parse(metadata.Replace("https://github.com/","https://example.org/")),"download URL");
    Reject(()=>Parse(metadata.Replace("\"draft\":false","\"draft\":true")),"stable");
    foreach(var u in new[]{"http://github.com/","https://github.com.invalid/","https://user@github.com/","https://github.com:444/","https://api.github.com/"})
        Reject(()=>Call("GitHub","Open",u,true,false),"redirect");
    var a=Verify(await Asset("15"),Parse(File.ReadAllText(dir+"15.json")));
    var b=await Asset("16");
    var dll=Verify(b,release);
    b[55]^=1;
    Reject(()=>Verify(b,release),"SHA-256 mismatch");
    Reject(()=>Verify(b[1..],release),"Incomplete");
    const string entry="BepInEx/plugins/EasyRed2HumanAI.dll";
    void Extract(byte[] bytes)=>Call("Archive","Extract",new MemoryStream(bytes),v,bh);
    foreach(var z in new[]{Zip(entry,entry),Zip("wrong.dll"),Zip(entry,"../foo"),Zip(entry,"other.dll"),Zip("README"),Zip(entry)[..40]})
        Reject(()=>Extract(z),"Invalid ZIP");
    var bad=Zip(entry); bad[Array.LastIndexOf(bad,(byte)80,bad.Length-23)+16]^=1;
    Reject(()=>Extract(bad),"checksum");
    File.WriteAllBytes(target,a);
    var old=Local();
    Check((Version)Field(old,"Version")==new Version(1,3,15),"real installed version");
    var extra=Path.Combine(plugins,Path.GetFileName(target));
    File.Copy(target,extra); Reject(()=>Local(),"Multiple copies"); File.Delete(extra);
    void Apply(object current,Func<bool> running,Action fault=null) =>
        Call("Installer","Apply",current,v,dll,report,running,fault);
    Reject(()=>Apply(old,()=>true),"Close Easy Red");
    Reject(()=>Apply(old,()=>false,()=>throw new IOException("test")),"restored and verified");
    Check(File.ReadAllBytes(target).SequenceEqual(a),"byte-identical rollback");
    Apply(old,()=>false);
    Check(File.ReadAllBytes(target).SequenceEqual(dll),"verified install");
    Check(File.ReadAllBytes(Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Single()).SequenceEqual(a),"backup");
    Reject(()=>Apply(Local(),()=>false),"already installed");
    Reject(()=>Apply(old,()=>false),"Installation changed");
    Check(File.ReadAllText(other)=="keep" && !Directory.GetFiles(plugins,"*.tmp",SearchOption.AllDirectories).Any(),"config and cleanup");
    Check(File.ReadAllText(Path.Combine(home,"Updater.log")).Contains("Backup restored"),"rollback log");
    var installedNow=Local();
    object Slot()=>Call("Previous","Find",installedNow);
    var slot=Slot();
    Check((Version)Field(slot,"Version")==new Version(1,3,15),"previous version");
    var bak=Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Single();
    void Restore(bool active)=>Call("Previous","Restore",installedNow,slot,(Func<bool>)(()=>active));
    Reject(()=>Restore(true),"Close Easy Red");
    File.AppendAllText(bak,"changed");
    Check(Slot()==null,"changed backup unavailable");
    Reject(()=>Restore(false),"Backup changed");
    Check(File.ReadAllBytes(target).SequenceEqual(dll),"no change on refusal");
    File.WriteAllBytes(bak,a);
    File.Delete(bak+".sha256");
    Check(Slot()!=null,"legacy log proves previous version");
    Restore(false);
    Check(File.ReadAllBytes(target).SequenceEqual(a) && File.ReadAllBytes(bak).SequenceEqual(a),"manual restore without rotation");
    Check(Call("Previous","Find",Local())==null,"no second restore");
    Apply(Local(),()=>false);
    Check(File.ReadAllBytes(target).SequenceEqual(dll),"update again");
    var seen=new List<int>();int failures=0;
    var lines=(string[])Call("Batch","Run",new[]{1,3,5},(Action<int>)(i=>{
        seen.Add(i);if(i==3)throw new IOException("injected");
    }),(Action<int,Exception>)((_,_)=>failures++));
    Check(seen.SequenceEqual(new[]{1,3,5}) && failures==1 && lines.Length==3,"isolated failure continues in order");
    // Build a metadata-only placeholder for an older installation. No plugin code is loaded.
    byte[] Previous(string name) {
        var md=new MetadataBuilder();
        md.AddModule(0,md.GetOrAddString(name+".dll"),md.GetOrAddGuid(Guid.NewGuid()),default,default);
        md.AddAssembly(md.GetOrAddString(name),new Version(0,6,9,0),default,default,0,AssemblyHashAlgorithm.None);
        md.AddTypeDefinition(TypeAttributes.NotPublic,default,md.GetOrAddString("<Module>"),default,
            MetadataTokens.FieldDefinitionHandle(1),MetadataTokens.MethodDefinitionHandle(1));
        var blob=new BlobBuilder();
        new ManagedPEBuilder(PEHeaderBuilder.CreateLibraryHeader(),new MetadataRootBuilder(md),new BlobBuilder()).Serialize(blob);
        return blob.ToArray();
    }
    foreach(var (index,id,name) in new[]{(1,"minimap","ER2.ReduxMinimap"),(2,"configurator","Redux.ModConfigurator")}) {
        var c=components.GetValue(index);
        var path=Path.Combine(plugins,name+".dll");
        object InstalledPlugin()=>Activator.CreateInstance(T("Installed"),root,c);
        Reject(()=>InstalledPlugin(),"not installed");
        var json=File.ReadAllText(dir+id+"-manifest.json");
        var data=File.ReadAllText(dir+id+".json");
        MemoryStream StreamOf(string str)=>new MemoryStream(Encoding.UTF8.GetBytes(str));
        object Manifest(string str)=>Call("Manifest","Parse",c,StreamOf(str));
        object Remote(object manifest)=>Call("Release","Parse",StreamOf(data),c,manifest);
        Reject(()=>Manifest(json.Replace("published","draft")),"Invalid or unpublished");
        Reject(()=>Manifest(json.Replace(id,"wrong")),"Invalid or unpublished");
        var m=Manifest(json);
        var r=Remote(m);
        Reject(()=>Remote(Manifest(json.Replace((string)Field(m,"archiveSha256"),new string('0',64)))),"does not match");
        var bytes=await Asset(id);
        Reject(()=>Verify(bytes,Remote(Manifest(json.Replace((string)Field(m,"dllSha256"),new string('0',64))))),"DLL SHA-256");
        var next=Verify(bytes,r);
        var version=(Version)Field(r,"Version");
        var prior=Previous(name);
        File.WriteAllBytes(path,prior);
        var installed=InstalledPlugin();
        Check((Version)Field(installed,"Version")==new Version(0,6,9),id+" synthetic old version");
        Reject(()=>Call("Runner","Apply",installed,release,report),"Component changed");
        void Install(byte[] payload,Action fault=null)=>Call("Installer","Apply",installed,version,payload,report,(Func<bool>)(()=>false),fault);
        Reject(()=>Install(dll),"Unexpected DLL identity");
        Reject(()=>Install(next,()=>throw new IOException("test")),"restored and verified");
        Check(File.ReadAllBytes(path).SequenceEqual(prior),id+" rollback");
        var unchanged=Directory.GetFiles(plugins,"*",SearchOption.AllDirectories).Where(f=>f!=path).ToDictionary(f=>f,File.ReadAllBytes);
        Install(next);
        Check((Version)Field(InstalledPlugin(),"Version")==version && File.ReadAllBytes(path).SequenceEqual(next),id+" verified upgrade");
        Check(unchanged.All(pair=>File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)),id+" isolated update");
        Check(Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Any(f=>File.ReadAllBytes(f).SequenceEqual(prior)),id+" backup");
        var snapshot=InstalledPlugin();
        Call("Previous","Restore",snapshot,Call("Previous","Find",snapshot),(Func<bool>)(()=>false));
        Check(File.ReadAllBytes(path).SequenceEqual(prior) && unchanged.All(pair=>File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)),id+" isolated manual restore");
        Install(next);
    }
    Check(Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Length==3,"independent backups");
    if(args.Length>2) {
        string fixtures=Path.GetFullPath(args[2]);
        foreach(var (i,id,name,plugin,oldV,nextV) in new[]{
          (3,"qol","ER2_PersonalModpack_QoL","er2.personalmodpack.qol","0.1.20","0.1.22"),
          (4,"ir","ER2_HistoricalIR_55C_Unified","er2.historicalir","0.5.0","0.5.1"),
          (5,"combatfeed","ER2.ReduxCombatFeed","er2.reduxcombatfeed","0.2.2","0.2.3")}) {
            var c=components.GetValue(i);
            var file=name+".dll";
            var dest=Path.Combine(plugins,file);
            var prior=File.ReadAllBytes(Path.Combine(fixtures,"old",file));
            var next=File.ReadAllBytes(Path.Combine(fixtures,"new",file));
            object Current()=>Activator.CreateInstance(T("Installed"),root,c);
            File.WriteAllBytes(dest,prior);
            string dynamicBundle=Path.Combine(plugins,"er2_historical_ir_dynamic");
            if(id=="ir"){
                Reject(()=>Current(),"Missing IR bundle");
                foreach(var bundleFile in Directory.GetFiles(Path.Combine(fixtures,"old"),"er2_historical_ir_*"))
                    File.Copy(bundleFile,Path.Combine(plugins,Path.GetFileName(bundleFile)));
                File.AppendAllText(dynamicBundle,"test");
                Reject(()=>Current(),"Unexpected IR bundle");
                File.Copy(Path.Combine(fixtures,"old",Path.GetFileName(dynamicBundle)),dynamicBundle,true);
            }
            if(id!="combatfeed"){File.AppendAllText(dest,"!");
            Reject(()=>Current(),"Unknown legacy");}
            File.WriteAllBytes(dest,prior);
            var previous=Current();
            Check((Version)Field(previous,"Version")==Version.Parse(oldV),id+" exact legacy recognition");
            using var mem=new MemoryStream();
            using(var zip=new ZipArchive(mem,ZipArchiveMode.Create,true)){
                using var item=zip.CreateEntry("BepInEx/plugins/"+file).Open(); item.Write(next);
            }
            var content=mem.ToArray();
            string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            string repository="AFisoW/Easy-Red-2-Redux",tag=id+"-v"+nextV,asset=id=="combatfeed"?"Redux-Combat-Feed-v"+nextV+".zip":"GobbyLab-Redux-"+(id=="ir"?"IR":"QoL")+"-v"+nextV+".zip";
            MemoryStream Json(object obj)=>new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(obj));
            object Policy(string set)=>Call("Manifest","Parse",c,Json(new{status="published",repository,component=id,pluginId=plugin,version=nextV,tag,asset,archiveSha256=Hash(content),dll=file,dllSha256=Hash(next),bundleSet=set}));
            if(id=="ir")Reject(()=>Policy("wrong"),"Invalid or unpublished");
            var remote=Call("Release","Parse",Json(new{tag_name=tag,draft=false,prerelease=false,assets=new[]{new{name=asset,state="uploaded",size=content.Length,digest="sha256:"+Hash(content),browser_download_url=$"https://github.com/{repository}/releases/download/{tag}/{asset}"}}}),c,Policy("55I"));
            var payload=Verify(content,remote);
            void Install(Action fault=null)=>Call("Installer","Apply",previous,Version.Parse(nextV),payload,report,(Func<bool>)(()=>false),fault);
            if(id=="ir"){
                File.AppendAllText(dynamicBundle,"test");
                Reject(()=>Install(),"Unexpected IR bundle");
                File.Copy(Path.Combine(fixtures,"old",Path.GetFileName(dynamicBundle)),dynamicBundle,true);
            }
            Reject(()=>Install(()=>throw new IOException("rollback")),"restored and verified");
            Check(File.ReadAllBytes(dest).SequenceEqual(prior),id+" rollback legacy");
            Install();
            Check((Version)Field(Current(),"Version")==Version.Parse(nextV) && File.ReadAllBytes(dest).SequenceEqual(next),id+" migration");
            var snapshot=Current();
            Call("Previous","Restore",snapshot,Call("Previous","Find",snapshot),(Func<bool>)(()=>false));
            Check(File.ReadAllBytes(dest).SequenceEqual(prior),id+" manual restore");
            Install();
            if(id=="qol")Check((Version)Call("Game","Read",Path.Combine(fixtures,"test1",file),c)==new Version(0,1,21),"QoL Test1");
        }
        Check(Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Length==6,"six independent backups");
        Check((Version)Call("Game","Read",Path.Combine(fixtures,"new","Redux.ModConfigurator.dll"),components.GetValue(2))==new Version(0,6,11),"Configurator .11");
    }
    Console.WriteLine($"{checks} checks passed");
} finally { Directory.Delete(root,true); }
public static class Sink { public static void Progress(string field,string message,int percent) {} }
