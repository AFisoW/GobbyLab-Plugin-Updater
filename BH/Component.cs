using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace BH;

// Trust policy lives here. No server-provided paths, repositories or component registrations.
internal sealed class Component
{
    internal readonly string Name, Repository, Assembly, Id, PluginId, Package;
    internal string Dll => Assembly + ".dll";
    internal string Entry => "BepInEx/plugins/" + Dll;
    internal string Api => "https://api.github.com/repos/" + Repository;
    internal string ManifestPath => "releases/" + Id + ".json";
    internal bool UsesManifest => PluginId != null;
    internal string TagPrefix => UsesManifest ? Id+"-v" : "v";
    internal string AssetName(string version) => Package + "-v" + version + (UsesManifest ? ".zip" : "-Plugin-Only.zip");

    // Existing published releases retain their original file names.
    internal bool Accepts(string asset,string version) =>
        asset == AssetName(version) || (Id == "configurator" &&
        (version == "0.6.11" || version == "0.6.10") && asset == "GobbyLab-Redux-Configurator-v"+version+".zip");

    private Component(string name, string repo, string assembly, string id, string package, string pluginId=null)
    {
        Name=name; Repository=repo; Assembly=assembly; Id=id; Package=package; PluginId=pluginId;
    }

    private const string Redux = "AFisoW/Easy-Red-2-Redux";
    internal static readonly Component[] All = {
        new("Battle Hardened","sudravirodhin/easy-red-2-ai","EasyRed2HumanAI","bh","EasyRed2HumanAI"),
        new("Redux Minimap",Redux,"ER2.ReduxMinimap","minimap","GobbyLab-Redux-Minimap","er2.reduxminimap"),
        new("Redux Control Center",Redux,"Redux.ModConfigurator","configurator","Redux-Control-Center","er2.reduxconfigurator"),
        new("Personal Modpack QoL",Redux,"ER2_PersonalModpack_QoL","qol","GobbyLab-Redux-QoL","er2.personalmodpack.qol"),
        new("Historical IR",Redux,"ER2_HistoricalIR_55C_Unified","ir","GobbyLab-Redux-IR","er2.historicalir"),
        new("Redux Combat Feed",Redux,"ER2.ReduxCombatFeed","combatfeed","Redux-Combat-Feed","er2.reduxcombatfeed")
    };
}

[DataContract]
internal sealed class Manifest
{
    [DataMember(IsRequired=true)] public string status { get; set; }
    [DataMember(IsRequired=true)] public string repository { get; set; }
    [DataMember(IsRequired=true)] public string component { get; set; }
    [DataMember(IsRequired=true)] public string pluginId { get; set; }
    [DataMember(IsRequired=true)] public string version { get; set; }
    [DataMember(IsRequired=true)] public string tag { get; set; }
    [DataMember(IsRequired=true)] public string asset { get; set; }
    [DataMember(IsRequired=true)] public string archiveSha256 { get; set; }
    [DataMember(IsRequired=true)] public string dll { get; set; }
    [DataMember(IsRequired=true)] public string dllSha256 { get; set; }
    [DataMember] public string bundleSet { get; set; }
    internal static Manifest Parse(Component c, Stream input)
    {
        var m=(Manifest)new DataContractJsonSerializer(typeof(Manifest)).ReadObject(input);
        Stop.Require(c.UsesManifest && m!=null && m.status=="published" && m.repository==c.Repository
            && (c.Id!="ir" || m.bundleSet=="55I") && m.component==c.Id && m.pluginId==c.PluginId && m.dll==c.Dll
            && Regex.IsMatch(m.version??"", @"\A[0-9]+\.[0-9]+\.[0-9]+\z") && Version.TryParse(m.version,out _)
            && m.tag==c.TagPrefix+m.version && c.Accepts(m.asset,m.version)
            && Regex.IsMatch(m.archiveSha256??"", @"\A[0-9a-f]{64}\z")
            && Regex.IsMatch(m.dllSha256??"", @"\A[0-9a-f]{64}\z"),
            "Invalid or unpublished component manifest.");
        return m;
    }
}
