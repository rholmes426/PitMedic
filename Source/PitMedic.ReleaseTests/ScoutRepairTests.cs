using System.Text;
using PitMedic.Models;
using PitMedic.Services;

internal static class ScoutRepairTests
{
    private static int _checks;
    private static void Check(bool value, string message) { _checks++; if (!value) throw new InvalidOperationException(message); }
    private static void Reject(Action action)
    {
        _checks++;
        try { action(); } catch (InvalidDataException) { return; } catch (System.Text.Json.JsonException) { return; }
        throw new InvalidOperationException("An ambiguous configuration must be rejected.");
    }

    public static void Run()
    {
        QueuedRepairTests.Run();
        const string json = "{\r\n \"RacelabLMUPlugin.dll\": {\" Enabled\": 1, \"Options\":{\"Enabled\":1}},\r\n \"Legacy.dll\":{\"Enabled\":1}, \"Off.dll\":{\" Enabled\":0}, \"Metadata\":{\"Enabled\":1}\r\n}";
        var expected = json.Replace("\" Enabled\": 1", "\" Enabled\": 0").Replace("\"Legacy.dll\":{\"Enabled\":1}", "\"Legacy.dll\":{\"Enabled\":0}");
        var raw = Encoding.UTF8.GetBytes(json);
        Check(Encoding.UTF8.GetString(PluginConfigurationPolicy.DisableEnabled(raw)) == expected,
            "Only enabled immediate DLL switches may change; padding, metadata, nested settings and formatting must remain intact.");
        var bom = new UTF8Encoding(true).GetPreamble().Concat(raw).ToArray();
        Check(PluginConfigurationPolicy.DisableEnabled(bom).SequenceEqual(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(expected))), "JSON BOM must be preserved.");
        var disabled = Encoding.UTF8.GetBytes(expected);
        Check(PluginConfigurationPolicy.DisableEnabled(disabled).SequenceEqual(disabled), "Disabled switches are a no-op.");
        foreach (var invalid in new[] { "[]", "{", "{\"a.dll\":{\" Enabled\":\"1\"}}", "{\"a.dll\":{\" Enabled\":true}}", "{\"a.dll\":{\" Enabled\":2}}", "{\"a.dll\":{\" Enabled\":1,\"Enabled\":0}}", "{\"a.dll\":{},\"A.dll\":{}}", "{\"../a.dll\":{\" Enabled\":1}}" })
            Reject(() => PluginConfigurationPolicy.DisableEnabled(Encoding.UTF8.GetBytes(invalid)));

        var root = Path.Combine(Path.GetTempPath(), "PitMedic-scout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var backups = Path.Combine(root, "Backups");
            var player = Path.Combine(root, "Player"); Directory.CreateDirectory(player);
            var config = Path.Combine(player, "CustomPluginVariables.JSON"); File.WriteAllBytes(config, raw);
            ScopedConfigurationRepair.Execute("lmu-disable-plugins", player, Path.Combine(backups,"plugins"), backups, CancellationToken.None);
            Check(File.ReadAllText(config) == expected, "The actual plugin transaction must use the bounded editor.");
            File.AppendAllText(config, "\n");
            ScopedConfigurationRepair.Execute("lmu-disable-plugins-restore", player, Path.Combine(backups,"plugins-restore"), backups, CancellationToken.None);
            Check(File.ReadAllBytes(config).SequenceEqual(raw), "Plugin Restore must recover the original bytes.");
            Check(File.ReadAllText(Path.Combine(backups,"plugins-restore","Files","CustomPluginVariables.JSON")) == expected + "\n", "Restore preserves subsequent changes.");

            foreach (var mode in new[] { "Monitor", "OpenXR", "OpenVR", "Oculus" }) File.WriteAllText(Path.Combine(player,$"rendererDX11{mode}.ini"), mode);
            File.WriteAllText(Path.Combine(player,"rendererDX11OpenXR-copy.ini"), "custom");
            File.WriteAllText(Path.Combine(player,"rendererDX11.ini"), "legacy");
            ScopedConfigurationRepair.Execute("iracing-renderer-openxr", player, Path.Combine(backups,"renderer"), backups, CancellationToken.None);
            Check(!File.Exists(Path.Combine(player,"rendererDX11OpenXR.ini")) && File.ReadAllText(Path.Combine(player,"rendererDX11Monitor.ini")) == "Monitor" && File.ReadAllText(Path.Combine(player,"rendererDX11OpenXR-copy.ini")) == "custom" && File.ReadAllText(Path.Combine(player,"rendererDX11.ini")) == "legacy", "Renderer recovery preserves every unrelated mode and wildcard-matching copy.");
            ScopedConfigurationRepair.Execute("iracing-renderer-openxr-restore", player, Path.Combine(backups,"renderer-restore"), backups, CancellationToken.None);
            Check(File.ReadAllText(Path.Combine(player,"rendererDX11OpenXR.ini")) == "OpenXR", "The selected mode can be restored.");
            Check(RepairEvidencePolicy.RendererRepair(new[] { "failed to parse rendererDX11OpenXR.ini" }) == "iracing-renderer-openxr", "Named failing renderer selects that mode.");
            Check(RepairEvidencePolicy.RendererRepair(new[] { "rendererDX11OpenXR.ini", "graphics error" }) is null, "A file list and unrelated failure must not identify a mode.");
            Check(RepairEvidencePolicy.RendererRepair(new[] { "failed rendererDX11OpenXR.ini and rendererDX11Monitor.ini" }) is null, "Multiple failing modes require a choice.");

            const string ini = "[Misc]\r\nirsdkEnableMem=0 ; keep\r\nirsdkUTF8SessionStr=0\r\nirsdkLog360Hz=1\r\n[Graphics DX11]\r\nUISafe=1\r\n[Other]\r\nUISafe=1\r\n";
            var app = Path.Combine(player,"app.ini"); File.WriteAllText(app,ini);
            ScopedConfigurationRepair.Execute("iracing-simhub-data-config",player,Path.Combine(backups,"simhub"),backups,CancellationToken.None);
            Check(File.ReadAllText(app) == ini.Replace("irsdkEnableMem=0","irsdkEnableMem=1"), "SimHub recovery preserves logging, encoding, unrelated keys and line endings.");
            ScopedConfigurationRepair.Execute("iracing-simhub-data-config-restore",player,Path.Combine(backups,"simhub-restore"),backups,CancellationToken.None);
            ScopedConfigurationRepair.Execute("iracing-ui-safe",player,Path.Combine(backups,"uisafe"),backups,CancellationToken.None);
            Check(File.ReadAllText(app) == ini.Replace("[Graphics DX11]\r\nUISafe=1", "[Graphics DX11]\r\nUISafe=0"), "UISafe recovery changes only its exact section.");
            foreach(var bad in new[]{"[Misc]\nirsdkEnableMem=0\nirsdkEnableMem=1", "[Other]\nirsdkEnableMem=0", "[Misc]\nirsdkEnableMem=true"})
                Reject(()=>ScopedConfigurationRepair.SetExistingBoolean(Encoding.UTF8.GetBytes(bad),"Misc","irsdkEnableMem","1"));

            var roaming = Path.Combine(root,"Roaming");
            var electron = Path.Combine(roaming,"iracing-electron","Cache","Cache_Data"); Directory.CreateDirectory(electron);
            File.WriteAllText(Path.Combine(electron,"index"),"old cache");
            Directory.CreateDirectory(Path.Combine(roaming,"OtherApp")); File.WriteAllText(Path.Combine(roaming,"OtherApp","keep"),"keep");
            ScopedConfigurationRepair.Execute("iracing-ui-cache",roaming,Path.Combine(backups,"ui-cache"),backups,CancellationToken.None);
            Check(!File.Exists(Path.Combine(electron,"index")) && File.ReadAllText(Path.Combine(roaming,"OtherApp","keep"))=="keep","UI recovery clears only the current user's selected cache tree.");
            File.WriteAllText(Path.Combine(electron,"index"),"new cache");
            ScopedConfigurationRepair.Execute("iracing-ui-cache-restore",roaming,Path.Combine(backups,"ui-cache-restore"),backups,CancellationToken.None);
            Check(File.ReadAllText(Path.Combine(electron,"index"))=="old cache","UI-cache Restore recovers the original.");
            Check(File.ReadAllText(Path.Combine(backups,"ui-cache-restore","Files","iracing-electron","Cache","Cache_Data","index"))=="new cache","UI-cache Restore preserves regenerated files.");

            File.WriteAllText(Path.Combine(player,"video.videosettings"),"desktop");
            File.WriteAllText(Path.Combine(player,"vr.videosettings"),"vr");
            ScopedConfigurationRepair.Execute("ace-vr-video-settings",player,Path.Combine(backups,"evo-vr"),backups,CancellationToken.None);
            Check(!File.Exists(Path.Combine(player,"vr.videosettings")) && File.ReadAllText(Path.Combine(player,"video.videosettings"))=="desktop","VR recovery preserves desktop settings.");
            ScopedConfigurationRepair.Execute("ace-vr-video-settings-restore",player,Path.Combine(backups,"evo-vr-restore"),backups,CancellationToken.None);
            Check(File.ReadAllText(Path.Combine(player,"vr.videosettings"))=="vr","VR settings support Restore.");
            Check(SimulatorLiveLogMonitor.MatchLine(GameKind.AssettoCorsaEvo,"failed to parse vr.videosettings")?.Id=="ace-vr-video-settings","VR parse failures select the VR-specific action.");
        }
        finally { Directory.Delete(root,true); }

        var evidence = new CollectedEvidence(0,0,[],false,[],[],[]);
        foreach (var kind in new[] { GameKind.AssettoCorsaEvo, GameKind.RaceRoom, GameKind.AssettoCorsaCompetizione, GameKind.Automobilista2 })
        {
            var game = GameDefinition.Supported.Single(g=>g.Kind==kind);
            var classification = new CrashClassification(CrashClassification.ApplicationFault,88,"Windows fault",[]);
            Check(RepairPlanner.Create(game,classification,evidence) is null,"A generic application fault must not reset settings.");
            var legacy = new IncidentRecord { Game=game.DisplayName, Classification=classification, RecommendedRepair=new RepairPlan {Id="ace-video-settings-reset"} };
            Check(RepairPlanner.TryCreateFromIncident(legacy) is null,"An old serialized recommendation must not bypass evidence checks.");
        }
        Check(SimulatorLiveLogMonitor.MatchLine(GameKind.AssettoCorsaEvo,"unhandled exception in audio backend")?.Id=="ace-unclassified-failure", "Unrelated EVO fatal errors still produce a finding without a graphics reset.");
        Check(SimulatorLiveLogMonitor.MatchLine(GameKind.AssettoCorsaCompetizione,"fatal error in audio backend")?.Id=="acc-unclassified-failure", "Unrelated ACC fatal errors still produce a finding without a graphics reset.");
        foreach (var line in new[] {"HTTP 503 Service Unavailable", "CEF HTTP 503 Service Unavailable", "BrowserData directory opened"})
            Check(!RepairEvidencePolicy.RaceRoomLocalCacheFailure(line),"Service failures and routine startup must not establish local corruption.");
        var oldSettings=new IncidentRecord{Game="Assetto Corsa EVO",Classification=new("Application fault",88,"Fault",["Loading Video.videosettings", "unhandled exception in audio backend"]),RecommendedRepair=new RepairPlan{Id="ace-video-settings-reset"}};
        Check(RepairPlanner.TryCreateFromIncident(oldSettings) is null,"A routine file mention plus a failure on another line must not select a reset.");
        var room=GameDefinition.Supported.Single(g=>g.Kind==GameKind.RaceRoom);
        Check(SimulatorLiveLogMonitor.MatchLine(GameKind.RaceRoom,"HTTP 503 Service Unavailable")?.Id=="raceroom-service-unavailable","Service unavailable remains detectable.");
        Check(SimulatorLiveLogMonitor.MatchLine(GameKind.RaceRoom,"BrowserData cache corrupt; failed to open")?.Id=="raceroom-browser-cache","A specific local cache failure remains repairable.");
        var local=new CrashClassification("RaceRoom browser failure",88,"Local cache error",["HTTP 503 Service Unavailable", "BrowserData cache corrupt; failed to open"]);
        Check(RepairPlanner.TryCreateFromIncident(new IncidentRecord{Game=room.DisplayName,Classification=local})?.Id == ProfileRecovery.RaceRoom("raceroom-browser-reset")?.Id,"A separate service failure must not change the local profile selection.");
        Check(RepairPlanner.TryCreateFromIncident(new IncidentRecord{Game=room.DisplayName,Classification=local with {Evidence=["CEF HTTP 503 Service Unavailable"]},RecommendedRepair=new RepairPlan{Id="raceroom-browser-reset"}}) is null,"Legacy HTTP 503 cache plans must be reassessed.");
        var signatures=new HashSet<string>(); var hints=new List<string>();
        LogCollector.DetectRepairSignatures(room,"CEF HTTP 503 Service Unavailable\nBrowserData cache corrupt; failed to open",signatures,hints);
        Check(signatures.Contains("raceroom-service-unavailable") && signatures.Contains("raceroom-browser-cache") && hints.Any(RepairEvidencePolicy.RaceRoomLocalCacheFailure),"Post-session parsing preserves independent service and local-cache evidence from the same file.");
        signatures.Clear(); hints.Clear();
        LogCollector.DetectRepairSignatures(room,"BrowserData directory opened\nUnrelated audio failure",signatures,hints);
        Check(!signatures.Contains("raceroom-browser-cache"),"An unrelated failure elsewhere in a file must not qualify a normal cache line.");
        foreach(var id in new[]{"iracing-simhub-data-config","iracing-ui-safe","iracing-renderer-openxr"})
            Check(UserRequestedRepairPolicy.CreatePlan(GameKind.IRacing,id) is {RequiresApproval:true},"New explicit actions require approval.");
        Check(UserRequestedRepairPolicy.CreatePlan(GameKind.AssettoCorsa,"iracing-simhub-data-config") is null,"Cross-product requests must fail.");
        Check(RepairPlanner.LoadingError49Plan(false) is null,"An unknown or standalone install must not start Steam verification for Error 49.");
        Check(RepairPlanner.LoadingError49Plan(true) is {Id:"iracing-error49-verify",RequiresApproval:true,SteamAppId:"266410",AffectedContentRelativePaths.Count:0},"Confirmed Steam Error 49 uses approval-gated verification without folder removal.");
        Console.WriteLine($"Scout repair regression checks passed ({_checks} checks).");
    }
}
