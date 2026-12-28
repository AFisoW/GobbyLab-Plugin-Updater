using System;
using System.IO;

namespace BH;

internal static class Backup
{
	public static string Keep(Installed old)
	{
		string text = Path.Combine(Log.Home, "Backups", Integrity.Id(old.PathName).Substring(0, 24));
		Directory.CreateDirectory(text);
		Game.Safe(text);
		string text2 = Path.Combine(text, "previous.bak");
		string text3 = text2 + "." + Guid.NewGuid().ToString("N");
		try
		{
			File.Copy(old.PathName, text3);
			Stop.Require(Integrity.Hash(text3) == old.Hash, "Backup verification failed.");
			if (File.Exists(text2))
			{
				Game.Safe(text2);
				File.Replace(text3, text2, null);
			}
			else
			{
				File.Move(text3, text2);
			}
			Stop.Require(Integrity.Hash(text2) == old.Hash, "Stored backup verification failed.");
			Log.Write("Backup verified " + text2);
			return text2;
		}
		finally
		{
			File.Delete(text3);
		}
	}

	public static void Restore(Installed old, string backup, string temp)
	{
		Log.Write("Rollback started");
		Stop.Require(Integrity.Hash(backup) == old.Hash, "Backup changed.");
		File.Copy(backup, temp);
		Stop.Require(Integrity.Hash(temp) == old.Hash, "Restore copy damaged.");
		if (File.Exists(old.PathName))
		{
			File.Replace(temp, old.PathName, null);
		}
		else
		{
			File.Move(temp, old.PathName);
		}
		Stop.Require(Integrity.Hash(old.PathName) == old.Hash && Game.Read(old.PathName,old.Target) == old.Version, "Restoration verification failed.");
		Log.Write("Backup restored and verified");
	}
}
