using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace BH;

internal static class Game
{
	

	public static bool Active()
	{
		string[] array = new string[2] { "Easy Red 2", "EasyRed2" };
		for (int i = 0; i < array.Length; i++)
		{
			Process[] processesByName = Process.GetProcessesByName(array[i]);
			Process[] array2 = processesByName;
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j].Dispose();
			}
			if (processesByName.Length != 0)
			{
				return true;
			}
		}
		return false;
	}

	public static void Safe(string path)
	{
		Stop.Require((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0, "Linked folders and files are not supported. Select the real installation.");
	}

	public static string Locate(string root, Component c)
	{
		Stop.Require(!string.IsNullOrWhiteSpace(root) && Path.IsPathRooted(root) && Directory.Exists(root), "Select the Easy Red 2 installation folder.");
		Stop.Require(Path.DirectorySeparatorChar != '\\' || (root.Length >= 3 && root[1] == ':' && (root[2] == '\\' || root[2] == '/')), "Select an absolute local game path.");
		root = Path.GetFullPath(root);
		if (Path.DirectorySeparatorChar == '\\')
		{
			Stop.Require(root.Length >= 3 && root[1] == ':' && root[2] == '\\', "Select a local game folder.");
		}
		Safe(root);
		string path = Path.Combine(root, "Easy Red 2.exe");
		string text = Path.Combine(root, "BepInEx");
		string text2 = Path.Combine(text, "plugins");
		Stop.Require(File.Exists(path), "Easy Red 2.exe is missing. Select the game folder.");
		Stop.Require(Directory.Exists(text2) && File.Exists(Path.Combine(text, "core", "BepInEx.Core.dll")), "BepInEx core or plugins folder missing. Check the existing installation.");
		Safe(path);
		Safe(text);
		Safe(text2);
		string text3 = null;
		Stack<string> stack = new Stack<string>();
		stack.Push(text2);
		while (stack.Count > 0)
		{
			string path2 = stack.Pop();
			foreach (string item in Directory.EnumerateDirectories(path2))
			{
				Safe(item);
				stack.Push(item);
			}
			foreach (string item2 in Directory.EnumerateFiles(path2, c.Dll))
			{
				if (Path.GetFileName(item2).Equals(c.Dll, StringComparison.OrdinalIgnoreCase))
				{
					Safe(item2);
					Stop.Require(text3 == null, "Multiple copies of " + c.Dll + " found. Keep only one active copy.");
					text3 = item2;
				}
			}
		}
		if (text3 == null) throw new MissingPlugin(c.Name);
		return text3;
	}

	public static Version Read(string path, Component c)
	{
		try
		{
			AssemblyName assemblyName = AssemblyName.GetAssemblyName(path);
			Stop.Require(assemblyName.Name == c.Assembly, "Unexpected DLL identity. No update allowed.");
			Version version = assemblyName.Version;
            if (c.Id=="ir" && version==new Version(0,0,0,0))
            {
                Stop.Require(Integrity.Hash(path)=="9df0c3c234e7de4789a334212cf566fddf678ca649a376def5bfaf3be5a43d18", "Unknown legacy IR DLL. Check the original file.");
                return new Version(0,5,0);
            }
            if (c.Id=="qol" && version==new Version(1,0,0,0))
            {
                Stop.Require(Integrity.Hash(path)=="3aed204323ff1bae74adaf775432d953b8d4fcd0ab8d55b1ba35b1b378c59810", "Unknown legacy QoL DLL. Check the original file.");
                return new Version(0,1,20);
            }
			Stop.Require(version != null && version.Build >= 0 && version.Revision == 0 && version.Major + version.Minor + version.Build > 0, "Unable to identify a valid DLL version.");
			Version version2 = new Version(version.Major, version.Minor, version.Build);
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(path);
			string[] array = new string[2] { versionInfo.FileVersion, versionInfo.ProductVersion };
			foreach (string text in array)
			{
				if (!string.IsNullOrWhiteSpace(text))
				{
					Stop.Require(Version.TryParse(text.Trim(), out var result) && result.Build >= 0 && result.Revision <= 0 && result.ToString(3) == version2.ToString(), "Conflicting DLL version information. Update blocked.");
				}
			}
			Log.Write("Checked " + path + " version " + version2);
			return version2;
		}
		catch (Stop)
		{
			throw;
		}
		catch (Exception ex)
		{
			Log.Write(ex.ToString());
			throw new Stop("Cannot read the " + c.Name + " DLL version. Check the file and permissions.");
		}
	}

	internal static void CheckBundles(string dll, Component component)
    {
        if (component.Id!="ir") return;
        void RequireBundle(string name, string expected)
        {
            string path=Path.Combine(Path.GetDirectoryName(dll),name);
            Stop.Require(File.Exists(path), "Missing IR bundle next to DLL: "+name);
            Safe(path);
            Stop.Require(Integrity.Hash(path)==expected,"Unexpected IR bundle: "+name);
        }
        RequireBundle("er2_historical_ir_dynamic","492a0ddf8130b65b83a9900c98dae9a63d2b4387093139975ff9dfc65eeaa9a5");
        RequireBundle("er2_historical_ir_54l_soft_illumination","baae268143c35f36b85a1a0b1d9906918b8a4ee90b454d67bda5951b2f3e8585");
    }

    public static int Compare(Version current, Version latest)
	{
		return current.CompareTo(latest);
	}
}
