using System.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace BH;

internal static class Window
{
	private const string Name = "GobbyLab Plugin Updater";

	private const int W = 1038;
    private static readonly IntPtr[] notes = new IntPtr[Component.All.Length];
    private static readonly string[] noteUrls = new string[Component.All.Length];

	private static int Offset => Component.All.Length*50 - 57;
    private static int H => 533+Offset;

	private static readonly IntPtr Z = IntPtr.Zero;

	private static readonly Native.Handler dispatch = Proc;

	private static readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();

	private static readonly Dictionary<string, string> values = new Dictionary<string, string>();

	private static readonly Dictionary<int, IntPtr> fonts = new Dictionary<int, IntPtr>();

	private static IntPtr win;

	private static IntPtr edit;

	private static IntPtr browse;

	private static IntPtr check,all;
    private static readonly IntPtr[] restore=new IntPtr[Component.All.Length];
    private static int Available => rows.Count(r=>r.CanInstall);

	private sealed class Row
    {
        internal Installed Local;
        internal Previous Prior;
        internal Release Remote;
        internal string Status="—";
        internal bool CanInstall => Local!=null && Remote!=null && Local.Target==Remote.Target && Local.Version<Remote.Version;
    }

    private static readonly Row[] rows = new Row[Component.All.Length];
    private static readonly IntPtr[] buttons = new IntPtr[Component.All.Length];

	private static IntPtr log;

	private static IntPtr instance;

	private static IntPtr editBrush;

	

	

	private static bool busy;

	private static bool error;

	private static bool done;

	private static int progress;

	private static double scale = 1.0;

	private const int bg = 1054489;

	private const int panel = 1647398;

	private const int gold = 16108919;

	private const int white = 15988726;

	private const int cyan = 8708288;

	private const int gray = 11254976;

	private static string origin = "";

	private static int S(int n)
	{
		return (int)Math.Round((double)n * scale);
	}

	private static int RGB(int v)
	{
		return ((v & 0xFF) << 16) | (v & 0xFF00) | (v >> 16);
	}

	private static IntPtr Font(int n)
	{
		if (!fonts.TryGetValue(n, out var value))
		{
			value = (fonts[n] = Native.CreateFont(-S(Math.Abs(n)), 0, 0, 0, (n > 0) ? 600 : 400, 0u, 0u, 0u, 1u, 0u, 0u, 5u, 0u, "Segoe UI"));
		}
		return value;
	}

	private static void Fill(IntPtr dc, Native.Rect r, int color)
	{
		IntPtr intPtr = Native.CreateSolidBrush(RGB(color));
		Native.FillRect(dc, ref r, intPtr);
		Native.DeleteObject(intPtr);
	}

	private static void Box(IntPtr dc, int x, int y, int w, int h, int color)
	{
		Fill(dc, new Native.Rect(S(x), S(y), S(w), S(h)), color);
	}

	private static void Label(IntPtr dc, int x, int y, int w, int h, string text, int size, int color, uint align = 0u)
	{
		Native.Rect r = new Native.Rect(S(x), S(y), S(w), S(h));
		Text(dc, r, text, size, color, align);
	}

	private static void Text(IntPtr dc, Native.Rect r, string s, int size, int c, uint align)
	{
		IntPtr obj = Native.SelectObject(dc, Font(size));
		Native.SetTextColor(dc, RGB(c));
		Native.SetBkMode(dc, 1);
		Native.DrawText(dc, s, -1, ref r, 0x800 | ((align == 8) ? 16 : (0x24 | align)));
		Native.SelectObject(dc, obj);
	}

	private static string Get(string k)
	{
		if (!values.TryGetValue(k, out var value))
		{
			return "—";
		}
		return value;
	}

	private static void Paint(IntPtr dc)
	{
		Box(dc, 0, 0, W, H, 1054489);
		Box(dc, 0, 0, W, 4, 16108919);
		Label(dc, 26, 17, 260, 20, "G O B B Y L A B", 13, 16108919);
		Label(dc, 24, 37, 600, 37, "GobbyLab Plugin Updater", 27, 15988726);
		Label(dc, 688, 40, 196, 30, "EASY RED 2    /    " + Changelog.AppVersion, 12, 11254976, 2u);
		Label(dc, 26, 85, 400, 20, "GAME FOLDER", 12, 11254976);
		Label(dc, 220, 85, 792, 20, origin, 12, 8708288, 2u);
		Box(dc, 26, 111, 876, 36, 1647398);
		Label(dc, 26, 157, 180, 22, "COMPONENT", 12, gray);
        Label(dc, 220, 157, 98, 22, "INSTALLED", 12, gray);
        Label(dc, 312, 157, 84, 22, "LATEST", 12, gray);
        Label(dc, 490, 157, 115, 22, "STATUS", 12, gray);
        Label(dc,400,157,86,22,"PREVIOUS",12,gray);
        int count=Available;
        Label(dc,159,470+Offset,290,40,busy?"Working…":count+" update"+(count==1?"":"s")+" available",16,count>0?gold:gray);
        for(int i=0;i<rows.Length;i++)
        {
            var row=rows[i];
            int y=184+i*50;
            Box(dc,26,y,(W-52),46,panel);
            Label(dc,38,y,177,46,Component.All[i].Name,15,white);
            Label(dc,220,y,98,46,row.Local?.Version.ToString()??"—",-15,white);
            Label(dc,312,y,84,46,row.Remote?.Version.ToString()??"—",-15,gold);
            Label(dc,400,y,86,46,row.Prior?.Version.ToString()??"—",-15,row.Prior==null?gray:cyan);
            Label(dc,490,y,128,46,row.Status,13,row.CanInstall ? gold : row.Status=="Current" ? cyan : gray);
        }
        Label(dc, 26, 259+Offset, 250, 25, "Download progress", 15, 15988726);
		Label(dc, 260, 259+Offset, 752, 25, Get("download"), 15, 11254976, 2u);
		Box(dc, 26, 292+Offset, (W-52), 6, 2700857);
		Box(dc, 26, 292+Offset, (W-52) * progress / 100, 6, 16108919);
		Label(dc, 26, 310+Offset, 180, 25, "Verification", -15, 11254976);
		Label(dc, 194, 310+Offset, 818, 25, Get("verify"), 15, 15988726, 2u);
		Label(dc, 26, 337+Offset, 180, 25, "Installation", -15, 11254976);
		Label(dc, 194, 337+Offset, 818, 25, Get("install"), 15, 15988726, 2u);
		int color = (error ? 16751496 : (done ? 8708288 : 16108919));
		Box(dc, 26, 377+Offset, (W-52), 74, 1647398);
		Box(dc, 26, 377+Offset, 3, 74, color);
		Label(dc, 42, 383+Offset, 590, 19, busy ? "IN PROGRESS" : (error ? "ACTION REQUIRED" : (done ? "RESULT" : "UPDATE STATUS")), 12, color);
		Label(dc, 42, 405+Offset, 952, 43, Get("status"), -16, 15988726, 8u);
	}

	private static IntPtr Add(int id, string caption, int x, int y, int w, int h, bool input = false)
	{
		IntPtr intPtr = Native.CreateWindowEx(0, input ? "EDIT" : "BUTTON", caption, (uint)(0x50010000 | (input ? 128 : 0)), S(x), S(y), S(w), S(h), win, (IntPtr)id, instance, Z);
		Stop.Require(intPtr != Z, "Cannot initialize application controls.");
		Native.SendMessage(intPtr, 48u, Font(input ? (-15) : 15), (IntPtr)1);
		if (!input)
		{
			Stop.Require(Read(intPtr) == caption, "Windows could not initialize the button labels. Please restart the updater.");
		}
		return intPtr;
	}

	private static string Read(IntPtr h)
	{
		StringBuilder stringBuilder = new StringBuilder(2048);
		Native.GetWindowText(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	private static void Refresh()
	{
		Native.EnableWindow(edit, !busy);
		Native.EnableWindow(browse, !busy);
		Native.EnableWindow(check, !busy && !string.IsNullOrWhiteSpace(Read(edit)));
		Native.EnableWindow(all,!busy && !Log.Failed && Available>0);
        for(int i=0;i<rows.Length;i++){
            Native.EnableWindow(buttons[i], !busy && !Log.Failed && rows[i].CanInstall);
            Native.EnableWindow(restore[i], !busy && !Log.Failed && rows[i].Prior!=null);
            var component=Component.All[i];
            string url=Changelog.PluginUrl(component,rows[i].Remote);
            Native.EnableWindow(notes[i], !busy && url!=null);
            if(noteUrls[i]!=url){
                noteUrls[i]=url;
                Tips.Add(win,notes[i],url==null ? "No verified release available." :
                    $"Open the release notes for {component.Name} {rows[i].Remote.Version} on GitHub in your default browser.",true);
            }
        }
		Native.InvalidateRect(win, Z, erase: false);
	}

	private static void Reset()
	{
		values.Clear();
		progress = 0;
		error = (done = false);
		for(int i=0;i<rows.Length;i++) rows[i]=new Row();
		values["status"] = "Click Browse to select your Easy Red 2 folder, or paste its path and click Check for updates.";
	}

	private static void Send(Action fn)
	{
		queue.Enqueue(fn);
		Native.PostMessage(win, 32769u, Z, Z);
	}

	private static void Show(string k, string s, int n = -1)
	{
		if (n < 0)
		{
			Log.Write(k + " " + s);
		}
		Send(delegate
		{
			values[k] = s;
			if (n >= 0)
			{
				progress = n;
			}
			if (k == "verify" || k == "install")
			{
				values["status"] = s + "…";
			}
			Native.InvalidateRect(win, Z, erase: false);
		});
	}

	private static void Detect(bool skipSaved)
	{
		busy = true;
		values["status"] = "Looking for Easy Red 2 in your Steam libraries…";
		Refresh();
		Thread thread = new Thread((ThreadStart)delegate
		{
			string path = null;
			string info;
			try
			{
				path = Discovery.Start(skipSaved, out info);
			}
			catch (Exception ex)
			{
				Log.Write("Detection failed: " + ex);
				info = "Steam detection unavailable. Click Browse to select the Easy Red 2 folder.";
			}
			Send(delegate
			{
				if (path == null)
				{
					busy = false;
					values["status"] = info;
					Refresh();
				}
				else
				{
					Native.SetWindowText(edit, path);
					origin = info;
					busy = false;
					Scan(!skipSaved);
				}
			});
		});
		thread.IsBackground = false;
		thread.Start();
	}

	private static void Finish(string message,bool failed)
    {
        busy=false;
        error=failed || Log.Failed;
        done=!error;
        values["status"]=Log.Failed ? "Log unavailable. Check your folder permissions." : message;
        Log.Write(values["status"]);
        Refresh();
    }

    private static void Scan(bool save=true)
    {
        if(busy) return;
        var root=Read(edit).Trim().Trim('"');
        Reset();
        busy=true;
        values["status"]="Checking installed plugins…";
        Refresh();
        new Thread(() =>
        {
            string firstError=null;
            int found=0, upgrades=0, unavailable=0;
            var missingRows=new List<int>();
            for(int i=0;i<Component.All.Length;i++)
            {
                int index=i;
                var c=Component.All[i];
                var row=new Row();
                Send(()=> { rows[index].Status="Checking…"; values["status"]="Checking "+c.Name+"…"; Refresh(); });
                try
                {
                    row.Local=new Installed(root,c);
                    row.Prior=Previous.Find(row.Local);
                    found++;
                    if(save && found==1)
                    {
                        try { File.WriteAllText(Runner.Settings,root); }
                        catch(Exception ex) { Log.Write(ex.ToString()); firstError="Could not save your game folder."; }
                    }
                    row.Remote=GitHub.Get(c);
                    row.Status=row.CanInstall ? "Available" : row.Local.Version==row.Remote.Version ? "Current" : "Newer locally";
                    if(row.CanInstall) upgrades++;
                }
                catch(Exception ex)
                {
                    bool missing=ex is MissingPlugin;
                    bool pending=ex is MissingManifest;
                    if (pending) unavailable++;
                    if (missing) missingRows.Add(index);
                    row.Status=missing ? "Not installed" : pending ? "No manifest" : "Check failed";
                    string detail=Log.Error(ex);
                    if(!missing && !pending && firstError==null) firstError=c.Name+": "+detail;
                }
                Log.Write(c.Name+" "+row.Status);
                Send(()=> { rows[index]=row; Refresh(); });
            }
            // Optional notes come last so installed plugins have priority for GitHub requests.
            foreach (int index in missingRows)
            {
                var component=Component.All[index];
                Send(()=>{ values["status"]="Checking release notes for "+component.Name+"…"; Refresh(); });
                try {
                    var release=GitHub.Get(component);
                    Send(()=>{ rows[index].Remote=release; Refresh(); });
                }
                catch(Exception e){ Log.Write("Optional notes unavailable for "+component.Name+": "+e.Message); }
            }
            string message=firstError ?? (found==0 ? "No supported plugins installed. Install a supported plugin first." :
                upgrades==0 && unavailable>0 ? "No updates found for checked plugins. Some release manifests are unavailable." :
                upgrades==0 ? "Installed plugins are up to date or newer." : "Close Easy Red 2, then choose Update or Update All.");
            Send(()=>Finish(message,firstError!=null || found==0));
        }).Start();
    }

    static void Reload(Row row,Installed old,bool failed)
    {
        Installed actual=null;
        try{actual=new Installed(old.Root,old.Target);}catch(Exception e){Log.Write(e.ToString());}
        var prior=Previous.Find(actual);
        Send(()=>{
            row.Local=actual;row.Prior=prior;
            if(failed || actual==null){row.Remote=null;row.Status="Recheck";}
            else if(row.Remote!=null)row.Status=row.CanInstall?"Available":actual.Version==row.Remote.Version?"Current":"Newer locally";
            else row.Status="Recheck";
            Refresh();
        });
    }

    static void Restore(int i)
    {
        var row=rows[i];var old=row.Local;var saved=row.Prior;
        if(busy || old==null || saved==null || Log.Failed)return;
        if(old.Root!=Read(edit).Trim().Trim('"')){Scan();return;}
        Runner.Closed();
        string name=old.Target.Name;
        if(Native.MessageBox(win,$"Restore {name} {saved.Version} over {old.Version}?\n\nThe current DLL will be replaced without a new backup. Your settings will stay in place.","Restore Backup",0x134u)!=6)return;
        busy=true;progress=0;values.Clear();values["status"]="Restoring "+name+"…";Refresh();
        new Thread(()=>{
            string failure=null;
            try{Previous.Restore(old,saved,Game.Active);}
            catch(Exception e){failure=Log.Error(e);}
            Reload(row,old,failure!=null);
            Send(()=>Finish(failure??(name+" "+saved.Version+" restored and verified."),failure!=null));
        }).Start();
    }

    static void UpdateAll()
    {
        if(busy || Log.Failed || Available==0)return;
        var indices=Enumerable.Range(0,rows.Length).Where(i=>rows[i].CanInstall).ToArray();
        if(indices.Any(i=>rows[i].Local.Root!=Read(edit).Trim().Trim('"'))){Scan();return;}
        Runner.Closed();
        busy=true;done=error=false;progress=0;values.Clear();values["status"]="Starting updates…";Refresh();
        new Thread(()=>{
            int failed=0,pos=0;
            var summary=Batch.Run(indices,i=>{
                var row=rows[i];var old=row.Local;var release=row.Remote;
                string step=(++pos)+" of "+indices.Length+"   "+old.Target.Name;
                Send(()=>{progress=0;values.Clear();values["status"]=step;row.Status="Updating…";Refresh();});
                Stop.Require(!Log.Failed,"Log unavailable.");
                Runner.Apply(old,release,(key,msg,n)=>{Show(key,msg,n);Send(()=>{values["status"]=step+"   "+msg;});});
                var current=new Installed(old.Root,old.Target);
                Stop.Require(current.Version==release.Version,"Check the installed version again.");
                Reload(row,old,false);
            },(i,e)=>{failed++;Reload(rows[i],rows[i].Local,true);});
            Send(()=>{
                string text=(indices.Length-failed)+" updated, "+failed+" failed.";
                values["download"]=values["verify"]=values["install"]="—";progress=failed==0?100:0;
                Finish(text+(failed>0?" Check the log before starting the game.":""),failed>0);
                Native.MessageBox(win,text+"\n\n"+string.Join("\n",summary),"Update All",failed>0?48u:64u);
            });
        }).Start();
    }

    private static void Install(int index)
    {
        var row=rows[index];
        if(busy || !row.CanInstall || Log.Failed) return;
        var c=Component.All[index];
        var old=row.Local;
        var release=row.Remote;
        if(c!=old.Target || old.Root!=Read(edit).Trim().Trim('"')) { Scan(); return; }
        busy=true;
        progress=0;
        error=done=false;
        values.Clear();
        values["status"]="Downloading "+c.Name+"…";
        row.Status="Updating…";
        Refresh();
        new Thread(() =>
        {
            try
            {
                Runner.Apply(old,release,Show);
                var actual=new Installed(old.Root,c);
                Stop.Require(actual.Version==release.Version,"Check the installed version again.");
                var prior=Previous.Find(actual);
                Send(()=> { row.Local=actual; row.Prior=prior; row.Status="Current"; Finish(c.Name+" updated and verified.",false); });
            }
            catch(Exception e)
            {
                string detail=Log.Error(e);
                Installed current=null;
                try { current=new Installed(old.Root,c); } catch(Exception read) { Log.Write(read.ToString()); }
                Send(()=> {
                    row.Local=current; row.Prior=Previous.Find(current); row.Remote=null; row.Status="Recheck";
                    if(values.ContainsKey("install")) values["install"]=detail.Contains("Backup restored") ? "Backup restored" : "Stopped";
                    else if(values.ContainsKey("verify")) values["verify"]="Failed";
                    else values["download"]="Stopped";
                    Finish(c.Name+": "+detail,true);
                });
            }
        }).Start();
    }

    private static void Pick()
	{
		IntPtr intPtr = Marshal.AllocHGlobal(520);
		IntPtr intPtr2 = Z;
		try
		{
			intPtr2 = Native.SHBrowseForFolder(new Native.Browse
			{
				owner = win,
				display = intPtr,
				title = "Select the Easy Red 2 installation folder"
			});
			if (!(intPtr2 == Z))
			{
				StringBuilder stringBuilder = new StringBuilder(260);
				if (!Native.SHGetPathFromIDList(intPtr2, stringBuilder))
				{
					throw new Stop("Choose a local folder or paste its path.");
				}
				Native.SetWindowText(edit, stringBuilder.ToString());
				Scan();
			}
		}
		finally
		{
			if (intPtr2 != Z)
			{
				Marshal.FreeCoTaskMem(intPtr2);
			}
			Marshal.FreeHGlobal(intPtr);
		}
	}

	private static IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l)
	{
		try
		{
			if (m == 32769)
			{
				Action result;
				while (queue.TryDequeue(out result))
				{
					result();
				}
				return Z;
			}
			switch (m)
			{
			case 2u:
				Native.PostQuitMessage(0);
				return Z;
			case 16u:
				if (busy)
				{
					Native.MessageBox(h, "Wait for the current operation to finish.", "GobbyLab Plugin Updater", 64u);
					return Z;
				}
				break;
			}
			switch (m)
			{
			case 20u:
				return (IntPtr)1;
			case 15u:
			{
				IntPtr intPtr = Marshal.AllocHGlobal(128);
				try
				{
					Paint(Native.BeginPaint(h, intPtr));
					Native.EndPaint(h, intPtr);
				}
				finally
				{
					Marshal.FreeHGlobal(intPtr);
				}
				return Z;
			}
			case 307u:
			case 312u:
				if (l == edit && edit != Z)
				{
					Native.SetTextColor(w, RGB(15988726));
					Native.SetBkColor(w, RGB(1647398));
					return editBrush;
				}
				break;
			}
			if (m == 273)
			{
				int num = (int)(w.ToInt64() & 0xFFFF);
				int num2 = (int)(w.ToInt64() >> 16);
				if (num == 10 && num2 == 768 && !busy && buttons[0] != Z)
				{
					origin = "";
					Reset();
					Refresh();
				}
				if (num2 == 0 && l != Z)
				{
					if (num == 7) Changelog.Open(win);
                    if (num == 5)
					{
						Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + Log.Name + "\"")
						{
							UseShellExecute = false
						});
					}
					if (!busy)
					{
						if (num == 12)
						{
							Pick();
						}
						if (num == 3)
						{
							Scan();
						}
						if(num==6) UpdateAll();
                        if(num>=300 && num<300+rows.Length)
                            Changelog.Open(win,Component.All[num-300],rows[num-300].Remote);
                        if(num>=200 && num<200+rows.Length) Restore(num-200);
                        if (num>=100 && num<100+rows.Length)
						{
							Install(num-100);
						}
					}
				}
				return Z;
			}
		}
		catch (Exception e)
		{
			Native.MessageBox(h, Log.Error(e), "GobbyLab Plugin Updater", 16u);
		}
		return Native.DefWindowProc(h, m, w, l);
	}

	[STAThread]
	private static void Main(string[] args)
	{
		try
		{
            if (SelfUpdate.IsHelper(args)) return;
			using Instance instance = new Instance(Runner.LockName);
			if (!instance.First)
			{
				Native.MessageBox(Z, "Another GobbyLab updater is running. Close it and retry.", "GobbyLab Plugin Updater", 64u);
				return;
			}
			bool skipSaved = Native.GetAsyncKeyState(16) < 0;
			Native.SetThreadUILanguage(1033);
			Runner.Setup();
            if (SelfUpdate.BeforeWindow(args,skipSaved)) return;
			Native.SetProcessDPIAware();
			Native.OleInitialize(Z);
			Window.instance = Native.GetModuleHandle(null);
			IntPtr dC = Native.GetDC(Z);
			scale = Math.Min((double)Native.GetDeviceCaps(dC, 88) / 96.0, Math.Min((double)(Native.GetSystemMetrics(0) - 40) / (double)W, (double)(Native.GetSystemMetrics(1) - 110) / (double)H));
			Native.ReleaseDC(Z, dC);
			Native.Class obj = new Native.Class
			{
				name = "GobbyLabPluginUpdater",
				proc = dispatch,
				instance = Window.instance,
				cursor = Native.LoadCursor(Z, (IntPtr)32512),
				icon = Native.LoadIcon(Window.instance, (IntPtr)32512)
			};
			Stop.Require(Native.RegisterClass(obj) != 0, "Cannot register the application window.");
			Native.Rect r = new Native.Rect(0, 0, S(W), S(H));
			Native.AdjustWindowRect(ref r, 46792704u, menu: false);
			int num = r.r - r.x;
			int num2 = r.b - r.y;
			editBrush = Native.CreateSolidBrush(RGB(1647398));
			Reset();
			win = Native.CreateWindowEx(0, obj.name, "GobbyLab Plugin Updater", 46792704u, (Native.GetSystemMetrics(0) - num) / 2, (Native.GetSystemMetrics(1) - num2) / 2, num, num2, Z, Z, Window.instance, Z);
			Stop.Require(win != Z, "Cannot create the application window.");
			edit = Add(10, "", 36, 118, 856, 24, input: true);
			browse = Add(12, "Browse…", 914, 111, 98, 36);
			log = Add(5, "Open log", 26, 470+Offset, 111, 40);
			check = Add(3, "Check for updates", 816, 470+Offset, 196, 40);
			all=Add(6,"Update All",628,470+Offset,170,40);
            var appNotes=Add(7,"Changelog",896,38,116,34);
            Tips.Add(win,appNotes,"Open the release notes for GobbyLab Plugin Updater "+Changelog.AppVersion+" on GitHub in your default browser.");
            Tips.Add(win,all,"Update installed plugins one at a time. Missing plugins are skipped.");
            for(int i=0;i<rows.Length;i++){
                buttons[i]=Add(100+i,"Update",626,190+i*50,92,34);
                restore[i]=Add(200+i,"Restore Backup",730,190+i*50,144,34);
                notes[i]=Add(300+i,"Changelog",886,190+i*50,116,34);
                Native.EnableWindow(notes[i],false);
                Tips.Add(win,notes[i],"No verified release available.");
                Tips.Add(win,buttons[i],"Update "+Component.All[i].Name+" and keep the previous version.");
                Tips.Add(win,restore[i],"Restore the previous DLL without backing up the current one.");
            }
			Detect(skipSaved);
			Native.ShowWindow(win, 1);
            SelfUpdate.Ready(args);
			Native.Msg m;
			while (Native.GetMessage(out m, Z, 0u, 0u) > 0)
			{
				if (!Native.IsDialogMessage(win, ref m))
				{
					Native.TranslateMessage(ref m);
					Native.DispatchMessage(ref m);
				}
			}
			Native.OleUninitialize();
			GC.KeepAlive(dispatch);
		}
		catch (Exception e)
		{
            if (SelfUpdate.Restarting(args)) { Log.Error(e); return; }
			Native.MessageBox(Z, Log.Error(e), "GobbyLab Plugin Updater", 16u);
		}
	}
}
