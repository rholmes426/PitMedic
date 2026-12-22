using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PitMedic.Models;

namespace PitMedic.Services;

public sealed record ConfigurationRepairOption(string Id, GameKind Game, string Title, string Description, string[] Files, bool IsCache = false);

public static class ScopedConfigurationRepair
{
    public const string RequestCategory = "User-requested troubleshooting";
    public const string RequestPrefix = "PitMedic requested repair: ";
    private const string ManifestName = "configuration-backup.json";
    private const int MaxFileBytes = 8 * 1024 * 1024;
    private const int MaxCacheFiles = 512;
    private const int MaxCacheBytes = 128 * 1024 * 1024;
    public const string RFactor2CacheId = "rfactor2-shader-cache";

    public static IReadOnlyList<ConfigurationRepairOption> Options { get; } = new[]
    {
        new ConfigurationRepairOption(ChampionshipSavePolicy.RepairId, GameKind.Automobilista2,
            "The Championship menu is blank",
            "Back up and isolate only the blank-named .sav in a single unambiguous AMS2 profile. Named slots and previous backups are preserved. Reopen Championship to test. Restore is available.", new[] { ".sav" }),
        new ConfigurationRepairOption("acc-trueforce-disable", GameKind.AssettoCorsaCompetizione,
            "Test a reported manufacturer wheel-library failure",
            "With ACC closed, disable the existing manufacturer-extras switch. Wheel lights or TrueForce may stop during the test. Bindings are preserved. Retry the same action and use Restore to undo the change.", new[] { "controls.json" }),
        new ConfigurationRepairOption("iracing-ui-cache", GameKind.IRacing,
            "iRacing UI is blank, frozen or stuck loading",
            "Preserve and clear the current user's iracing-electron cache, then restart the Helper Service. Close iRacing, its UI and updater first. This can sign you out and discard unsaved UI state. Restore is available. Start the UI again and retest the same screen.", new[] { "iracing-electron" }, IsCache: true),
        new ConfigurationRepairOption("ace-video-settings-reset", GameKind.AssettoCorsaEvo,
            "EVO desktop display settings are broken",
            "For EVO 0.5.2 and later, preserve and regenerate only video.videosettings in the Windows Saved Games ACE folder. VR, controls, setups and historical Documents files are preserved. Close EVO and updates first. Desktop display preferences may reset; Restore is available.", new[] { "video.videosettings" }),
        new ConfigurationRepairOption("ace-vr-video-settings", GameKind.AssettoCorsaEvo,
            "EVO VR fails while desktop mode works",
            "For EVO 0.5.2 and later, preserve and regenerate only vr.videosettings in the Windows Saved Games ACE folder. Desktop settings, controls, setups and historical Documents files are preserved. Close EVO and updates first. VR preferences may reset; Restore is available. Retest in the same headset.", new[] { "vr.videosettings" }),
        new ConfigurationRepairOption("iracing-simhub-data-config", GameKind.IRacing,
            "SimHub receives no iRacing live data",
            "After trying SimHub's game configuration check, enable only the existing irsdkEnableMem setting in [Misc] of app.ini. Close iRacing and its UI/updater first. Logging, encoding and force feedback settings are preserved. Restore is available; retest live data in a practice session.", new[] { "app.ini" }),
        new ConfigurationRepairOption("iracing-ui-safe", GameKind.IRacing,
            "iRacing UI is stuck on Welcome to iRacing",
            "Change only the existing UISafe setting from 1 to 0 in [Graphics DX11] of app.ini. Close the simulator, UI and updater first. Backups and Restore are available. This is specific to the Welcome-screen symptom.", new[] { "app.ini" }),
        new ConfigurationRepairOption("lmu-disable-plugins", GameKind.LeMansUltimate,
            "Isolate a suspected third-party plugin crash",
            "Temporarily disable the enabled top-level DLL entries in CustomPluginVariables.JSON. Overlays, telemetry and other plugins will stop until restored. Nested options and already-disabled entries are preserved. Close LMU and updates first, approve the change and retry the same session. Restore is available.", new[] { "CustomPluginVariables.JSON" }),
        new ConfigurationRepairOption("iracing-renderer-monitor", GameKind.IRacing,
            "iRacing Monitor display settings are broken",
            "Back up and regenerate only rendererDX11Monitor.ini for the selected Monitor mode. Other display modes, legacy files and user copies are preserved. Close iRacing and updates first. Display preferences for this mode may reset; Restore is available.", new[] { "rendererDX11Monitor.ini" }),
        new ConfigurationRepairOption("iracing-renderer-openxr", GameKind.IRacing,
            "iRacing OpenXR display settings are broken",
            "Back up and regenerate only rendererDX11OpenXR.ini for the selected OpenXR mode. Other display modes, legacy files and user copies are preserved. Close iRacing and updates first. Display preferences for this mode may reset; Restore is available.", new[] { "rendererDX11OpenXR.ini" }),
        new ConfigurationRepairOption("iracing-renderer-openvr", GameKind.IRacing,
            "iRacing OpenVR display settings are broken",
            "Back up and regenerate only rendererDX11OpenVR.ini for the selected OpenVR mode. Other display modes, legacy files and user copies are preserved. Close iRacing and updates first. Display preferences for this mode may reset; Restore is available.", new[] { "rendererDX11OpenVR.ini" }),
        new ConfigurationRepairOption("iracing-renderer-oculus", GameKind.IRacing,
            "iRacing Oculus display settings are broken",
            "Back up and regenerate only rendererDX11Oculus.ini for the selected Oculus mode. Other display modes, legacy files and user copies are preserved. Close iRacing and updates first. Display preferences for this mode may reset; Restore is available.", new[] { "rendererDX11Oculus.ini" }),
        new ConfigurationRepairOption(RFactor2CacheId, GameKind.RFactor2,
            "Rebuild shader and track caches",
            "Back up generated shaders and track cache files for rFactor 2 to rebuild. Close the simulator and its tools first. The first track load can take longer. Restore is available.",
            new[] { "Shaders", "CBash" }, IsCache: true),
        new ConfigurationRepairOption("ac-video-config", GameKind.AssettoCorsa,
            "Original AC display settings are broken",
            "Preserve video.ini and let the original Assetto Corsa rebuild its display settings. Close the game, launcher and Content Manager first. Resolution, VR and display preferences may need reconfiguration. Restore is available.",
            new[] { "video.ini" }),
        new ConfigurationRepairOption("ac-controls-config", GameKind.AssettoCorsa,
            "Original AC wheel or pedals do not respond",
            "Preserve controls.ini and let the original Assetto Corsa rebuild its active bindings. Close the game, launcher and Content Manager first. Remap and recalibrate afterward; saved presets and setups are preserved. Restore is available.",
            new[] { "controls.ini" }),
        new ConfigurationRepairOption("iracing-socket-connection", GameKind.IRacing,
            "Connection error 10057, 10035 or 10054",
            "Try iRacing's supported connection setting. Changes only connect_sockets in core.ini. Restore the original setting if the same connection test still fails.",
            new[] { "core.ini" }),
        new ConfigurationRepairOption("iracing-spotter-loading-error-63", GameKind.IRacing,
            "Loading Error 63 (spotter sound)",
            "Preserve app.ini and let iRacing regenerate it. Application preferences may reset; setups, paints, replays and spotter packages are preserved.",
            new[] { "app.ini" }),
        new ConfigurationRepairOption("lmu-controller-config", GameKind.LeMansUltimate,
            "Wheel, pedals or buttons stopped working",
            "Preserve LMU's four controller files and let the game rebuild them. Try reconnecting and rebinding first. You may need to remap controls and recalibrate.",
            new[] { "direct input.json", "current controls.json", "keyboard.json", "gamepad.json" })
    }.Concat(ScoutSettings.Options()).ToArray();

    public static string BaseId(string id) => id.EndsWith("-restore", StringComparison.Ordinal)
        ? id[..^"-restore".Length] : id;

    public static ConfigurationRepairOption? Find(string id) =>
        Options.FirstOrDefault(x => x.Id.Equals(BaseId(id), StringComparison.Ordinal));

    public static bool IsSupported(string id) => Find(id) is not null;
    public static bool IsRestore(string id) => IsSupported(id) && id.EndsWith("-restore", StringComparison.Ordinal);

    public static RepairPlan? CreatePlan(GameKind game, string id)
    {
        var option = Find(id);
        if (option is null || option.Game != game) return null;
        var restore = IsRestore(id);
        return new RepairPlan
        {
            Id = id, Game = GameDefinition.Supported.Single(x => x.Kind == game).DisplayName,
            Title = restore ? (option.IsCache ? "Restore previous cached files" : "Restore previous configuration") : option.Title,
            Summary = restore
                ? "Restore the latest successful backup for this repair. Current files are preserved separately first. Close the simulator and any update before continuing."
                : option.Description,
            Safety = RepairSafety.Significant, RequiresApproval = true, EstimatedMinutes = option.IsCache ? 3 : 1,
            Steps = new[] { "Confirm simulator and updates are closed", "Preserve original files",
                option.IsCache
                    ? (restore ? "Restore backed-up cache files" : "Clear the generated cache files")
                    : (restore ? "Restore the previous configuration" : "Apply the scoped configuration repair"),
                "Verify file changes, then retest the same symptom" },
            References = RepairKnowledgeBase.ReferencesForPlan(option.Id)
        };
    }

    public static RepairPlan? FromRequest(IncidentRecord incident)
    {
        if (incident.Classification.Category != RequestCategory || incident.Classification.Evidence.Count != 1) return null;
        var line = incident.Classification.Evidence[0];
        if (!line.StartsWith(RequestPrefix, StringComparison.Ordinal)) return null;
        var game = GameDefinition.Supported.FirstOrDefault(x => x.DisplayName == incident.Game);
        return game is null ? null : CreatePlan(game.Kind, line[RequestPrefix.Length..]);
    }

    public static string Execute(string id, string root, string backupRoot, string backupsParent, CancellationToken token, string? selectedSave = null)
    {
        var option = Find(id) ?? throw new InvalidOperationException("Unsupported configuration repair.");
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("The simulator configuration folder was not found.");
        CheckPath(root, option.Files[0]);
        CheckPath(backupRoot, ManifestName);
        token.ThrowIfCancellationRequested();

        if (option.Id == ScoutSettings.Dx11 && File.Exists(CheckPath(root, "dx11_config.ini")))
            throw new IOException("Two possible LMU configuration names. Verify the active path before continuing.");
        if (IsRestore(id)) return Restore(option, root, backupRoot, backupsParent, token);

        if (option.Id == ChampionshipSavePolicy.RepairId)
        {
            var name = selectedSave ?? ChampionshipSavePolicy.BlankSave(root);
            if (!ChampionshipSavePolicy.IsAllowed(name)) throw new InvalidDataException("Unexpected championship save path.");
            option = option with { Files = new[] { name } };
        }
        var originals = ReadFiles(option, root);
        if (option.Id == ScoutSettings.Boot && originals.Count == 0)
        {
            var path = CheckPath(root, "core.ini");
            var created = ScoutSettings.Edit([]);
            var journal = Preserve(option, root, backupRoot, originals, false);
            token.ThrowIfCancellationRequested();
            var temporary = path + ".pitmedic-" + Guid.NewGuid().ToString("N");
            try
            {
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { file.Write(created); file.Flush(true); }
                RequireBytes(temporary, created);
                token.ThrowIfCancellationRequested();
                File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            RequireBytes(path, created);
            WriteManifest(backupRoot, journal with { Completed = true });
            return "Created the installation core.ini. Reboot manually and retest IPv6.";
        }
        if (originals.Count == 0) throw new FileNotFoundException(option.IsCache
            ? "No supported cached files were found. Nothing was changed."
            : "None of the expected configuration files exists. Nothing was changed.");
        var replacements = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, bytes) in originals)
            replacements[name] = option.Id switch
            {
                ScoutSettings.Overlay => ScoutSettings.Borderless(bytes),
                ScoutSettings.Boot => ScoutSettings.Edit(bytes),
                _ when option.Id.StartsWith(ScoutSettings.Farm + "-", StringComparison.Ordinal) => ScoutSettings.Edit(bytes, option.Id[(ScoutSettings.Farm.Length+1)..]),
                "iracing-socket-connection" => EnableSocketConnection(bytes),
                "iracing-simhub-data-config" => SetExistingBoolean(bytes, "Misc", "irsdkEnableMem", "1"),
                "iracing-ui-safe" => SetExistingBoolean(bytes, "Graphics DX11", "UISafe", "0"),
                "lmu-disable-plugins" => PluginConfigurationPolicy.DisableEnabled(bytes),
                "acc-trueforce-disable" => DisableManufacturerExtras(bytes),
                _ => null
            };
        if (replacements.All(x => x.Value is not null && originals[x.Key].SequenceEqual(x.Value)))
            return "The selected setting is already in the requested state. Nothing was changed and the previous backup is retained. Retest the symptom or review another cause.";

        var manifest = Preserve(option, root, backupRoot, originals, false);
        var changed = new List<string>();
        try
        {
            foreach (var (name, original) in originals)
            {
                token.ThrowIfCancellationRequested();
                var path = CheckPath(root, name);
                RequireBytes(path, original);
                changed.Add(name);
                if (replacements[name] is byte[] next) WriteAtomic(path, next);
                else File.Delete(path);
            }
            foreach (var (name, next) in replacements)
            {
                var path = CheckPath(root, name);
                if (next is null && File.Exists(path)) throw new IOException("A configuration file reappeared during repair. Close the simulator and retry.");
                if (next is not null) RequireBytes(path, next);
            }
            WriteManifest(backupRoot, manifest with { Completed = true });
        }
        catch
        {
            foreach (var name in changed.AsEnumerable().Reverse())
            {
                var path = CheckPath(root, name);
                var next = replacements[name];
                if (!File.Exists(path) || next is not null && File.ReadAllBytes(path).SequenceEqual(next))
                    WriteAtomic(path, originals[name]);
            }
            throw;
        }
        if (option.IsCache && option.Id == RFactor2CacheId)
            return "The generated rFactor 2 cache files were backed up and cleared. Relaunch rFactor 2 and retry the same track. Use Restore last backup if needed.";
        return option.Id == "iracing-socket-connection"
            ? "connect_sockets was set to 1 in [Communications]. The original core.ini is preserved. Retry the same connection; use Restore last backup if it does not help."
            : "The selected configuration change was verified and the original files were preserved. Start the simulator and retest the same symptom. Use Restore last backup to return to the previous configuration.";
    }

    internal static byte[] DisableManufacturerExtras(byte[] bytes)
    {
        var (encoding, preamble) = EncodingFor(bytes);
        var utf8 = Encoding.UTF8.GetBytes(encoding.GetString(bytes, preamble, bytes.Length - preamble));
        using var document = JsonDocument.Parse(utf8);
        if (document.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected an ACC settings object.");
        const string key = "enableManufacturerExtras";
        var matches = document.RootElement.EnumerateObject().Where(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1 || matches[0].Name != key || matches[0].Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new InvalidDataException("The existing ACC manufacturer-extras switch could not be identified uniquely.");
        if (!matches[0].Value.GetBoolean()) return bytes;
        var reader = new Utf8JsonReader(utf8);
        while (reader.Read())
        {
            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1 || !reader.ValueTextEquals(key)) continue;
            reader.Read();
            var start = checked((int)reader.TokenStartIndex);
            var end = checked((int)reader.BytesConsumed);
            var text = Encoding.UTF8.GetString(utf8.AsSpan(0, start)) + "false" + Encoding.UTF8.GetString(utf8.AsSpan(end));
            return bytes[..preamble].Concat(encoding.GetBytes(text)).ToArray();
        }
        throw new InvalidDataException("ACC configuration changed during parsing.");
    }

    public static byte[] EnableSocketConnection(byte[] bytes) => SetExistingBoolean(bytes, "Communications", "connect_sockets", "1");

    public static byte[] SetExistingBoolean(byte[] bytes, string sectionName, string keyName, string targetValue)
    {
        if (targetValue is not ("0" or "1")) throw new InvalidDataException("Unsupported target value.");
        var (encoding, preambleLength) = EncodingFor(bytes);
        var text = encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength);
        var section = Regex.Matches(text, @"(?m)^[ \t]*\[" + Regex.Escape(sectionName) + @"\][ \t]*(?:[;#][^\r\n]*)?\r?$", RegexOptions.IgnoreCase);
        if (section.Count != 1) throw new InvalidDataException("The configuration must contain exactly one [" + sectionName + "] section.");
        var start = section[0].Index + section[0].Length;
        var following = Regex.Match(text[start..], @"(?m)^[ \t]*\[[^\]\r\n]+\]");
        var end = following.Success ? start + following.Index : text.Length;
        var body = text[start..end];
        var keys = Regex.Matches(body, @"(?m)^(?<before>[ \t]*" + Regex.Escape(keyName) + @"[ \t]*=[ \t]*)(?<value>[^;#\r\n]*)(?<tail>[;#][^\r\n]*)?\r?$", RegexOptions.IgnoreCase);
        if (keys.Count != 1 || keys[0].Groups["value"].Value.Trim() is not ("0" or "1"))
            throw new InvalidDataException("The existing " + keyName + " setting is missing, duplicated or unsupported. Nothing was changed.");
        var key = keys[0].Groups["value"];
        var valueStart = start + key.Index;
        var value = key.Value;
        var trailing = value[value.TrimEnd().Length..];
        text = text[..valueStart] + targetValue + trailing + text[(valueStart + key.Length)..];
        return bytes[..preambleLength].Concat(encoding.GetBytes(text)).ToArray();
    }

    internal static (Encoding Encoding, int PreambleLength) EncodingFor(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE })) return (new UnicodeEncoding(false, false, true), 2);
        if (bytes.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF })) return (new UnicodeEncoding(true, false, true), 2);
        if (bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) return (new UTF8Encoding(false, true), 3);
        return (new UTF8Encoding(false, true), 0);
    }

    private static Dictionary<string, byte[]> ReadFiles(ConfigurationRepairOption option, string root)
    {
        var result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var files = option.IsCache ? EnumerateCacheFiles(option, root) : option.Files;
        var bytesRemaining = option.IsCache ? MaxCacheBytes : int.MaxValue;
        foreach (var name in files)
        {
            var path = CheckPath(root, name);
            if (!File.Exists(path)) continue;
            if (option.IsCache && result.Count == MaxCacheFiles)
                throw new InvalidDataException("The cache has too many files for this repair. Nothing was changed.");
            var bytes = ReadBounded(path, option.IsCache ? bytesRemaining : MaxFileBytes);
            bytesRemaining -= bytes.Length;
            result.Add(name, bytes);
        }
        return result;
    }

    private static IEnumerable<string> EnumerateCacheFiles(ConfigurationRepairOption option, string root)
    {
        if (option.Id == "iracing-ui-cache")
        {
            var pending = new Stack<string>(option.Files);
            var visited = 0;
            while (pending.Count > 0)
            {
                if (++visited > MaxCacheFiles) throw new InvalidDataException("The cache has too many directories for a bounded repair.");
                var relative = pending.Pop();
                var folder = CheckPath(root, relative);
                if (!Directory.Exists(folder)) continue;
                foreach (var file in Directory.EnumerateFiles(folder))
                {
                    var name = Path.GetRelativePath(root, file);
                    CheckPath(root, name);
                    yield return name;
                }
                foreach (var child in Directory.EnumerateDirectories(folder))
                {
                    var name = Path.GetRelativePath(root, child);
                    CheckPath(root, name);
                    pending.Push(name);
                }
            }
            yield break;
        }
        foreach (var directory in option.Files)
        {
            var path = CheckPath(root, directory);
            if (!Directory.Exists(path)) continue;
            foreach (var file in Directory.EnumerateFiles(path))
            {
                var name = Path.Combine(directory, Path.GetFileName(file));
                if (IsAllowedFile(option, name)) yield return name;
            }
        }
    }

    private static bool IsAllowedFile(ConfigurationRepairOption option, string name)
    {
        if (option.Id == ChampionshipSavePolicy.RepairId) return ChampionshipSavePolicy.IsAllowed(name);
        if (!option.IsCache) return option.Files.Contains(name, StringComparer.OrdinalIgnoreCase);
        if (option.Id == "iracing-ui-cache")
            return name.StartsWith("iracing-electron" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && !Path.IsPathRooted(name) && !name.Split(Path.DirectorySeparatorChar).Any(part => part is ".." or ".");
        var directory = Path.GetDirectoryName(name);
        var leaf = Path.GetFileName(name);
        if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(leaf)
            || leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || !option.Files.Contains(directory, StringComparer.OrdinalIgnoreCase)) return false;
        var extension = directory.Equals("Shaders", StringComparison.OrdinalIgnoreCase) ? ".rrshd" : ".cbash";
        return Path.GetExtension(leaf).Equals(extension, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] ReadBounded(string path, int maximumBytes)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > maximumBytes)
            throw new InvalidDataException("The files exceed the supported backup size. Nothing was changed.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private sealed record Snapshot(string Name, string Sha256);
    private sealed record Manifest(string RepairId, string Root, Snapshot[] Files, bool IsRestore, bool Completed = false);

    private static Manifest Preserve(ConfigurationRepairOption option, string root, string backupRoot,
        Dictionary<string, byte[]> originals, bool restore)
    {
        Directory.CreateDirectory(backupRoot);
        var manifest = new Manifest(option.Id, Path.GetFullPath(root),
            originals.Select(x => new Snapshot(x.Key, Hash(x.Value))).ToArray(), restore);
        foreach (var (name, bytes) in originals)
        {
            var folder = Path.Combine(backupRoot, "Files");
            var target = CheckPath(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes);
            stream.Flush(true);
        }
        WriteManifest(backupRoot, manifest);
        return manifest;
    }

    private static string Restore(ConfigurationRepairOption option, string root, string backupRoot, string backupsParent, CancellationToken token)
    {
        var candidates = Directory.Exists(backupsParent)
            ? Directory.EnumerateDirectories(backupsParent).OrderByDescending(Directory.GetCreationTimeUtc).Take(2000)
            : Enumerable.Empty<string>();
        Manifest? selected = null;
        string? selectedFolder = null;
        foreach (var folder in candidates)
        {
            var path = CheckPath(folder, ManifestName);
            if (!File.Exists(path) || new FileInfo(path).Length > (option.IsCache ? 256 * 1024 : 32768)) continue;
            Manifest? manifest;
            try { manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path)); } catch { continue; }
            if (manifest is null || string.IsNullOrWhiteSpace(manifest.Root) || manifest.Files is null || manifest.IsRestore || manifest.RepairId != option.Id
                || !Path.GetFullPath(manifest.Root).Equals(Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) continue;
            if (!manifest.Completed)
            {
                // An interrupted CreateNew handoff can leave a verified default file and its empty journal.
                if (option.Id == ScoutSettings.Boot && manifest.Files.Length == 0
                    && File.Exists(CheckPath(root, "core.ini")))
                {
                    selected = manifest; selectedFolder = folder; break;
                }
                // A process interruption after removing one save must leave a usable
                // recovery journal. Ignore preparations whose original still exists.
                if (option.Id != ChampionshipSavePolicy.RepairId || manifest.Files is not { Length: 1 }
                    || !ChampionshipSavePolicy.IsAllowed(manifest.Files[0].Name)
                    || File.Exists(CheckPath(root, manifest.Files[0].Name))) continue;
            }
            selected = manifest; selectedFolder = folder; break;
        }
        if (selected is null || selectedFolder is null) throw new FileNotFoundException("No completed backup for this repair and configuration folder was found.");
        if (option.Id == ScoutSettings.Boot && selected.Files.Length == 0)
        {
            var path = CheckPath(root, "core.ini");
            var created = ScoutSettings.Edit([]);
            RequireBytes(path, created);
            var journal = Preserve(option, root, backupRoot, new() { ["core.ini"] = created }, true);
            token.ThrowIfCancellationRequested();
            RequireBytes(path, created);
            File.Delete(path);
            WriteManifest(backupRoot, journal with { Completed = true });
            return "Removed the unchanged installation core.ini created by PitMedic. Reboot manually and retest.";
        }
        if (selected.Files.Length == 0 || selected.Files.Length > (option.IsCache ? MaxCacheFiles : option.Files.Length)
            || selected.Files.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Files.Length)
            throw new InvalidDataException("The repair backup manifest is invalid.");
        var restoreFiles = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var bytesRemaining = option.IsCache ? MaxCacheBytes : int.MaxValue;
        foreach (var snapshot in selected.Files)
        {
            if (!IsAllowedFile(option, snapshot.Name)) throw new InvalidDataException("The backup contains an unexpected file.");
            var file = CheckPath(Path.Combine(selectedFolder, "Files"), snapshot.Name);
            var bytes = ReadBounded(file, option.IsCache ? bytesRemaining : MaxFileBytes);
            if (Hash(bytes) != snapshot.Sha256) throw new InvalidDataException("The backup failed its integrity check.");
            restoreFiles.Add(snapshot.Name, bytes);
            bytesRemaining -= bytes.Length;
        }
        if (option.Id == ChampionshipSavePolicy.RepairId)
            option = option with { Files = restoreFiles.Keys.ToArray() };
        var current = ReadFiles(option, root);
        var safety = Preserve(option, root, backupRoot, current, true);
        var changed = new List<string>();
        try
        {
            foreach (var (name, bytes) in restoreFiles)
            {
                token.ThrowIfCancellationRequested();
                var path = CheckPath(root, name);
                if (current.TryGetValue(name, out var original)) RequireBytes(path, original);
                else if (File.Exists(path)) throw new IOException("Configuration changed during restore.");
                changed.Add(name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                WriteAtomic(path, bytes);
                RequireBytes(path, bytes);
            }
            WriteManifest(backupRoot, safety with { Completed = true });
        }
        catch
        {
            foreach (var name in changed.AsEnumerable().Reverse())
            {
                var path = CheckPath(root, name);
                if (!File.Exists(path) || File.ReadAllBytes(path).SequenceEqual(restoreFiles[name]))
                {
                    if (current.TryGetValue(name, out var original)) WriteAtomic(path, original);
                    else if (File.Exists(path)) File.Delete(path);
                }
            }
            throw;
        }
        return option.IsCache
            ? "The backed-up cache files were restored. Current files were preserved separately first. Restart the application and retest the same symptom."
            : "The original configuration was restored. Files that were present before Restore are preserved in this repair's backup. Retest the same simulator session.";
    }

    private static void WriteManifest(string root, Manifest value) =>
        WriteAtomic(CheckPath(root, ManifestName), JsonSerializer.SerializeToUtf8Bytes(value, new JsonSerializerOptions { WriteIndented = true }));

    private static string Hash(byte[] value) => Convert.ToHexString(SHA256.HashData(value));
    private static void RequireBytes(string path, byte[] expected)
    {
        if (!File.Exists(path) || !ReadBounded(path, expected.Length).SequenceEqual(expected))
            throw new IOException("Configuration changed while the repair was being prepared. Nothing else will be changed.");
    }

    internal static string CheckPath(string root, string name)
    {
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) || Path.IsPathRooted(name))
            throw new InvalidDataException("A repair path is invalid.");
        var fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var target = Path.GetFullPath(Path.Combine(fullRoot, name));
        var prefix = Path.EndsInDirectorySeparator(fullRoot) ? fullRoot : fullRoot + Path.DirectorySeparatorChar;
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || target == fullRoot)
            throw new InvalidDataException("A repair path is outside the expected folder.");
        for (var current = target; !string.IsNullOrWhiteSpace(current); current = Path.GetDirectoryName(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new UnauthorizedAccessException("Repair cannot follow a symbolic link or junction.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return target;
    }

    private static void WriteAtomic(string path, byte[] bytes)
    {
        var temporary = path + ".pitmedic-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { stream.Write(bytes); stream.Flush(true); }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
