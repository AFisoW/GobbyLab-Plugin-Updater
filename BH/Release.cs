using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace BH;

[DataContract]
internal sealed class Release
{
	public Version Version;

	public Asset Zip;

	public string Expected;

	internal Component Target;
    internal string DllHash;

	[DataMember(IsRequired = true)]
	public string tag_name { get; set; }

	[DataMember(IsRequired = true)]
	public bool prerelease { get; set; }

	[DataMember(IsRequired = true)]
	public bool draft { get; set; }

	[DataMember(IsRequired = true)]
	public Asset[] assets { get; set; }

	public static Release Parse(Stream s, Component c, Manifest manifest)
	{
		Release release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(s);
		Stop.Require(c.UsesManifest == (manifest != null) && release != null && !release.draft && !release.prerelease
            && (release.tag_name??"").StartsWith(c.TagPrefix,StringComparison.Ordinal), "No valid stable GitHub release was found.");
        string version = release.tag_name.Substring(c.TagPrefix.Length);
        Stop.Require(Regex.IsMatch(version, @"\A[0-9]+\.[0-9]+\.[0-9]+\z") && Version.TryParse(version, out release.Version)
            && release.Version.ToString()==version, "Unexpected release version.");
        release.Target=c;
        string name = manifest?.asset ?? c.AssetName(version);
        Stop.Require(c.Accepts(name,version), "Unexpected package name.");
        List<Asset> list = (release.assets ?? Array.Empty<Asset>()).Where((Asset a) => a != null && string.Equals(a.name, name, StringComparison.OrdinalIgnoreCase)).ToList();
		Stop.Require(list.Count == 1, "Expected exactly one matching plugin ZIP for this release.");
		Asset asset = (release.Zip = list[0]);
		Stop.Require(asset.name == name && asset.state == "uploaded" && asset.browser_download_url == "https://github.com/" + c.Repository + "/releases/download/" + release.tag_name + "/" + name, "Unexpected release filename, state or download URL.");
		Stop.Require(asset.size > 0 && asset.size <= 67108864, "Invalid or oversized release archive.");
		Stop.Require(Regex.IsMatch(asset.digest ?? "", "\\Asha256:[0-9a-fA-F]{64}\\z"), "GitHub did not provide a complete SHA-256 digest. Installation blocked.");
		release.Expected = asset.digest.Substring(7).ToLowerInvariant();
		Log.Write("Release " + release.tag_name + " " + name + " bytes=" + asset.size + " expected SHA-256=" + release.Expected);
		if (manifest != null)
        {
            Stop.Require(manifest.component==c.Id && manifest.pluginId==c.PluginId && manifest.tag==release.tag_name
                && manifest.archiveSha256==release.Expected, "Release does not match the component manifest.");
            release.DllHash=manifest.dllSha256;
        }
        return release;
	}
}
