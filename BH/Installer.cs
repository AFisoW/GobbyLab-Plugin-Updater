using System;
using System.IO;

namespace BH;

internal static class Installer
{
	private sealed class OriginalIntact : Exception
	{
	}

	public static void Apply(Installed old, Version latest, byte[] dll, Report report, Func<bool> active, Action afterReplace = null)
	{
		Stop.Require(Game.Compare(old.Version, latest) < 0, "This version is already installed or newer.");
		string dest = old.PathName;
		string text = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
		Ready();
		report("install", "Creating backup");
		string text2 = Backup.Keep(old);
		bool flag = false;
		try
		{
			report("install", "Preparing DLL");
			string text3;
			using (MemoryStream s = new MemoryStream(dll))
			{
				text3 = Integrity.Hash(s);
			}
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(dll, 0, dll.Length);
				fileStream.Flush(flushToDisk: true);
			}
			Stop.Require(Integrity.Hash(text) == text3 && Game.Read(text,old.Target) == latest, "The new DLL does not match the release version.");
			report("install", "Installing update");
			Ready();
			Stop.Require(Integrity.Hash(text2) == old.Hash, "Backup changed. Installation stopped.");
			Stop.Require(!active(), "Close Easy Red 2 and try again.");
			flag = true;
			File.Replace(text, dest, null);
			afterReplace?.Invoke();
			Stop.Require(File.Exists(dest) && Integrity.Hash(dest) == text3 && Game.Read(dest,old.Target) == latest, "Installed DLL verification failed.");
			Log.Write("Installed and verified SHA-256=" + text3);
            Previous.Record(old,text3);
			report("install", "Installed and verified");
		}
		catch (Exception ex)
		{
			Log.Write("Installation failed: " + ex);
			if (!flag)
			{
				throw;
			}
			try
			{
				if (File.Exists(dest) && Integrity.Hash(dest) == old.Hash)
				{
					throw new OriginalIntact();
				}
				string text4 = text + ".restore";
				try
				{
					Backup.Restore(old, text2, text4);
				}
				finally
				{
					File.Delete(text4);
				}
			}
			catch (OriginalIntact)
			{
				throw new Stop("Installation failed. Original DLL is unchanged.");
			}
			catch (Exception ex2)
			{
				Log.Write("ROLLBACK FAILED " + ex2?.ToString() + " backup=" + text2);
				throw new Stop("Rollback failed. Do not start the game. See the log for the backup path.");
			}
			throw new Stop("Installation failed. Backup restored and verified.");
		}
		finally
		{
			File.Delete(text);
		}
		void Ready()
		{
			Stop.Require(!active(), "Close Easy Red 2 and try again.");
			Stop.Require(Game.Locate(old.Root,old.Target) == dest && Integrity.Hash(dest) == old.Hash, "Installation changed. Check for updates again.");
			Game.CheckBundles(dest,old.Target);
            Stop.Require(!Log.Failed, "Log unavailable. Update stopped.");
		}
	}
}
