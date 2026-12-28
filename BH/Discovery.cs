using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace BH;

internal static class Discovery
{
	private const string AppId = "1324780";

	private static readonly Regex Pair = new Regex("^[ \\t]*\"([^\"\\r\\n]+)\"[ \\t]+\"([^\"\\r\\n]*)\"", RegexOptions.Multiline);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int RegGetValueW(IntPtr key, string sub, string name, uint flags, IntPtr type, StringBuilder value, ref uint bytes);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetDriveType(string root);

	private static string Registry(int hive, string sub, string name, uint view)
	{
		StringBuilder stringBuilder = new StringBuilder(32768);
		uint bytes = 65536u;
		int num = RegGetValueW(new IntPtr(hive), sub, name, view | 6, IntPtr.Zero, stringBuilder, ref bytes);
		switch (num)
		{
		case 0:
			return stringBuilder.ToString();
		default:
			Log.Write("Registry lookup returned " + num + " for " + sub);
			break;
		case 2:
		case 3:
			break;
		}
		return null;
	}

	private static bool Local(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
		{
			return false;
		}
		if (Path.DirectorySeparatorChar != '\\')
		{
			return true;
		}
		if (!Regex.IsMatch(path, "^[A-Za-z]:[\\\\/]"))
		{
			return false;
		}
		uint driveType = GetDriveType(path.Substring(0, 2) + "\\");
		if (driveType != 2)
		{
			return driveType == 3;
		}
		return true;
	}

	private static string Normalize(string path)
	{
		if (path == null)
		{
			return null;
		}
		try
		{
			path = path.Trim().Trim('"');
			if (Local(path))
			{
				return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Invalid candidate: " + ex.Message);
		}
		return null;
	}

	private static string Read(string path, int limit)
	{
		try
		{
			if (File.Exists(path) && new FileInfo(path).Length <= limit)
			{
				return File.ReadAllText(path);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Cannot read " + path + " " + ex.Message);
		}
		return "";
	}

	internal static IEnumerable<string> Paths(string vdf)
	{
		foreach (Match item in Pair.Matches(vdf))
		{
			string value = item.Groups[1].Value;
			if (value.Equals("path", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(value, "^\\d+$"))
			{
				string text = item.Groups[2].Value.Replace("\\\\", "\\");
				if (text.Length > 1 && (Path.IsPathRooted(text) || Regex.IsMatch(text, "^[A-Za-z]:[\\\\/]")))
				{
					yield return text;
				}
			}
		}
	}

	private static string InstallDir(string manifest)
	{
		string text = null;
		string text2 = null;
		foreach (Match item in Pair.Matches(manifest))
		{
			string value = item.Groups[1].Value;
			if (value.Equals("appid", StringComparison.OrdinalIgnoreCase))
			{
				text = item.Groups[2].Value;
			}
			if (value.Equals("installdir", StringComparison.OrdinalIgnoreCase))
			{
				text2 = item.Groups[2].Value;
			}
		}
		if (text != "1324780" || string.IsNullOrWhiteSpace(text2) || text2.Trim() != text2 || text2.EndsWith(".") || text2.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || text2.Contains(":") || text2.Contains("\\"))
		{
			return null;
		}
		return text2;
	}

	private static bool Valid(string path)
	{
		if (path == null || !File.Exists(Path.Combine(path, "Easy Red 2.exe")))
		{
			return false;
		}
		try
		{
			foreach (var c in Component.All)
            {
                try { Game.Read(Game.Locate(path,c),c); return true; }
                catch (Stop e) { Log.Write(c.Name + ": " + e.Message); }
            }
            return false;
		}
		catch (Exception ex)
		{
			Log.Write("Skipped game path " + path + " " + ex.Message);
			return false;
		}
	}

	internal static string Find(string previous, IEnumerable<string> roots, IEnumerable<string> direct, out string message)
	{
		string text = Normalize(previous);
		if (Valid(text))
		{
			message = "Saved game folder";
			Log.Write(message + " " + text);
			return text;
		}
		if (!string.IsNullOrEmpty(previous))
		{
			Log.Write("Saved game folder no longer valid. Searching Steam.");
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in direct)
		{
			string text2 = Normalize(item);
			if (text2 != null)
			{
				hashSet2.Add(text2);
			}
		}
		HashSet<string> hashSet3 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string root in roots)
		{
			string text3 = Normalize(root);
			if (text3 == null || !hashSet3.Add(text3))
			{
				continue;
			}
			hashSet.Add(text3);
			string[] array = new string[2] { "steamapps", "config" };
			foreach (string path in array)
			{
				foreach (string item2 in Paths(Read(Path.Combine(text3, path, "libraryfolders.vdf"), 2097152)))
				{
					string text4 = Normalize(item2);
					if (text4 != null)
					{
						hashSet.Add(text4);
					}
				}
			}
		}
		foreach (string item3 in hashSet)
		{
			string path2 = Path.Combine(item3, "steamapps");
			string text5 = InstallDir(Read(Path.Combine(path2, "appmanifest_1324780.acf"), 262144));
			if (text5 != null)
			{
				hashSet2.Add(Path.Combine(path2, "common", text5));
			}
			hashSet2.Add(Path.Combine(path2, "common", "Easy Red 2"));
		}
		string text6 = null;
		foreach (string item4 in hashSet2)
		{
			if (Valid(item4))
			{
				Log.Write("Steam candidate " + item4);
				if (text6 != null)
				{
					message = "Multiple installations found. Click Browse to select the one you want to update.";
					Log.Write(message);
					return null;
				}
				text6 = item4;
			}
		}
		message = ((text6 == null) ? "No matching installation found. Click Browse to select the Easy Red 2 folder." : "Detected via Steam");
		Log.Write(message + ((text6 == null) ? "" : (" " + text6)));
		return text6;
	}

	private static IEnumerable<string> SteamRoots()
	{
		yield return Registry(-2147483647, "Software\\Valve\\Steam", "SteamPath", 0u);
		uint[] array = new uint[2] { 131072u, 65536u };
		foreach (uint view in array)
		{
			yield return Registry(-2147483646, "SOFTWARE\\Valve\\Steam", "InstallPath", view);
		}
		Environment.SpecialFolder[] array2 = new Environment.SpecialFolder[2]
		{
			Environment.SpecialFolder.ProgramFilesX86,
			Environment.SpecialFolder.ProgramFiles
		};
		foreach (Environment.SpecialFolder folder in array2)
		{
			yield return Path.Combine(Environment.GetFolderPath(folder), "Steam");
		}
		string[] logicalDrives = Environment.GetLogicalDrives();
		foreach (string drive in logicalDrives)
		{
			if (Local(drive))
			{
				yield return Path.Combine(drive, "SteamLibrary");
				yield return Path.Combine(drive, "Steam");
				yield return Path.Combine(drive, "Program Files (x86)", "Steam");
			}
		}
	}

	private static IEnumerable<string> SteamGames()
	{
		uint[] array = new uint[2] { 131072u, 65536u };
		foreach (uint view in array)
		{
			yield return Registry(-2147483646, "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Steam App 1324780", "InstallLocation", view);
		}
	}

	public static string Start(bool skipSaved, out string message)
	{
		return Find(skipSaved ? null : Read(Runner.Settings, 8192), SteamRoots(), SteamGames(), out message);
	}
}
