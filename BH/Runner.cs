using System.Globalization;
using System.IO;
using System.Net;

namespace BH;

internal static class Runner
{
	internal const string LockName = "Global\\GobbyLab.BattleHardened.Updater.1";

	internal static string Settings => Path.Combine(Log.Home, "game.txt");

	internal static void Closed()
	{
		Stop.Require(!Game.Active(), "Close Easy Red 2 and try again.");
	}

	internal static void Apply(Installed old, Release r, Report report)
	{
		Stop.Require(old.Target == r.Target, "Component changed. Check again.");
		Closed();
		Stop.Require(Game.Compare(old.Version, r.Version) < 0, "The selected update is no longer needed.");
		byte[] dll = Download.Fetch(r, report);
		report("verify", "Archive verified");
		Installer.Apply(old, r.Version, dll, report, Game.Active);
	}

	internal static void Setup()
	{
		CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
		CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
		ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
		Log.Init();
	}
}
