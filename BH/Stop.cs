using System;

namespace BH;

internal class Stop : Exception
{
	public Stop(string text)
		: base(text)
	{
	}

	public static void Require(bool ok, string text)
	{
		if (!ok)
		{
			throw new Stop(text);
		}
	}
}

internal sealed class MissingManifest : Stop { internal MissingManifest() : base("No published manifest found.") {} }

internal sealed class MissingPlugin : Stop
{
    internal MissingPlugin(string name) : base(name+" is not installed.") {}
}
