using System;
using System.IO;
using System.Net;

namespace BH;

internal static class Log
{
	public static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GobbyLab", "Plugin Updater");

	public static bool Failed;

	public static string Name => Path.Combine(Home, "Updater.log");

	public static void Init()
	{
		Directory.CreateDirectory(Home);
		if (File.Exists(Name) && new FileInfo(Name).Length > 524288)
		{
			File.Copy(Name, Name + ".old", overwrite: true);
			File.Delete(Name);
		}
		Write("Starting " + Changelog.AppVersion);
		Stop.Require(!Failed, "Cannot write the log. Check your Local AppData permissions.");
	}

	public static void Write(string s)
	{
		try
		{
			lock (typeof(Log))
			{
				File.AppendAllText(Name, DateTime.UtcNow.ToString("o") + "  " + s.Replace("\r", " ").Replace("\n", " ") + Environment.NewLine);
			}
		}
		catch
		{
			Failed = true;
		}
	}

	public static string Error(Exception e)
	{
		Write(e.ToString());
		if (e is Stop)
		{
			return e.Message;
		}
		if (e is UnauthorizedAccessException)
		{
			return "Access denied. Check folder permissions.";
		}
		if (e is WebException)
		{
			return "GitHub connection failed. Check your network or try again later.";
		}
		if (e is IOException)
		{
			return "File or transfer error. Check free space, permissions and locked files.";
		}
		return "Operation failed. See the log for details.";
	}
}
