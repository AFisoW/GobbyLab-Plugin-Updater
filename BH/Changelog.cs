using System;
using System.Diagnostics;

namespace BH;

internal static class Changelog
{
    internal static readonly string AppVersion = typeof(Changelog).Assembly.GetName().Version.ToString(3);
    internal static string UpdaterUrl() => "https://github.com/" + SelfUpdate.Repo + "/releases/tag/v" + AppVersion;

    // Only the pinned repository and canonical tag for this exact row can reach the shell.
    internal static string PluginUrl(Component c, Release r)
    {
        if (c == null || r == null || r.Target != c || r.draft || r.prerelease ||
            r.Version == null || r.Version.Build < 0 || r.Version.Revision >= 0) return null;
        string tag = c.TagPrefix + r.Version;
        return r.tag_name == tag ? "https://github.com/" + c.Repository + "/releases/tag/" + tag : null;
    }

    internal static void Open(IntPtr owner, Component component = null, Release release = null)
    {
        string url = component == null ? UpdaterUrl() : PluginUrl(component, release);
        if (url == null) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
        catch (Exception e)
        {
            Log.Write(e.ToString());
            Native.MessageBox(owner, "Could not open your default browser. Check your HTTPS browser settings.\n\n"+url, "Changelog", 48u);
        }
    }
}
