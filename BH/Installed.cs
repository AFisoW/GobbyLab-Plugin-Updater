using System;
using System.IO;

namespace BH;

internal sealed class Installed
{
	public readonly string Root;

	public readonly string PathName;

	public readonly string Hash;

	public readonly Version Version;

	public readonly Component Target;

	public Installed(string root, Component c)
	{
		Target = c;
		Root = root;
		PathName = Game.Locate(root,c);
        Game.CheckBundles(PathName,c);
		using (FileStream s = File.OpenRead(PathName))
		{
			Version = Game.Read(PathName,c);
			Hash = Integrity.Hash(s);
		}
		Log.Write("Installed DLL SHA-256=" + Hash);
	}
}
