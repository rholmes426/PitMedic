using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using PitMedic.Models;

namespace PitMedic.Services;

// Rebuild the allowlist on every request. No path supplied by an incident is used for I/O.
internal static class ProfileRecovery
{
    private const string Backup = ".PitMedic-original";
    private const string Room = "RaceRoom Racing Experience";
    private const string Error3 = "iracing-reset-user-config";
    private static readonly string[] Vr = ["graphicsconfigopenvrdx11.xml", "openvrsettings.xml", "graphicsconfigoculusdx11.xml", "oculussettings.xml"];
    private static readonly string[] Saves = ["default.sav", "default.controllersettings.v1.03.sav"];
    private static readonly string[] Names = Saves.Concat(Vr).ToArray();
    internal static bool Failure(string line) => line.Length <= 512
        && Regex.IsMatch(line, @"\b(failed|failure|corrupt(ed)?|invalid|unreadable|cannot|unable|parse error|couldn’t|couldn't)\b", RegexOptions.IgnoreCase)
        && !Regex.IsMatch(line, @"\b(no|not|never|without|resolved|recovered|success(ful(ly)?)?|previous|old|archive|backup)\b", RegexOptions.IgnoreCase);
    internal static bool ProfileLine(string line) => Regex.IsMatch(line,
        @"default\.sav|controllersettings|controller config|openvr|oculus|tuning ?setups?|vehiclesetups|\bprofile\b", RegexOptions.IgnoreCase);
    internal static bool Dx11Failure(string line) => Failure(line)
        && Regex.IsMatch(line.Replace('\\','/'), @"(?:(?:^|[\s'""=:])(?:UserData/)?|/UserData/)config_dx11\.ini(?=$|[\s'"",:)])", RegexOptions.IgnoreCase)
        && !line.Contains("dx11_config.ini", StringComparison.OrdinalIgnoreCase);

    internal sealed record Target(GameKind Game, string Id, string Root, string Name, bool Folder = false)
    {
        public string PathName => Path.GetFullPath(Path.Combine(Root, Name));
        public string Key => Id + "@" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(PathName.ToUpperInvariant())))[..24];
        public bool Exists(string suffix) => Folder ? Directory.Exists(PathName + suffix) : File.Exists(PathName + suffix);
        public ConfigurationRepairOption Option(bool restore) => new(Key + (restore ? "-restore" : ""), Game,
            (restore ? "Restore " : "Reset ") + Name,
            (restore ? "Preserve any replacement alongside the original, then restore " :
                "Confirm this is the active location. Move only this item to a sibling .PitMedic-original backup and retest. You may need to reconfigure settings or controls. Restore is available in Repair Tools for ") + PathName
            + (restore ? "" : Id switch
            {
                "raceroom-shader-reset" => ". The first shader rebuild takes longer.",
                "raceroom-browser-reset" => ". You may have to sign in again.",
                "raceroom-graphics-reset" or "ams2-graphics-reset" or "acc-game-user-settings-reset" => ". Recheck desktop resolution and display mode after restarting. Other profiles, controls and settings are not moved.",
                "raceroom-profile-reset" => ". This moves all settings and bindings. Try the single-item repairs first.",
                _ => ""
            }),
            []);
    }

    internal static Target[] Targets(GameKind game, string? documents = null, string? localAppData = null)
    {
        var docs = documents ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!Path.IsPathFullyQualified(docs)) return [];
        var items = new List<Target>();
        if (game == GameKind.IRacing) items.Add(new(game, Error3, docs, "iRacing", true));
        if (game == GameKind.Automobilista2)
        {
            var root = Path.Combine(docs, "Automobilista 2");
            // Desktop graphics is a symptom-selected test only; it is not in Names, the automatic profile selector.
            items.Add(new(game, "ams2-graphics-reset", root, "graphicsconfigdx11.xml"));
            foreach (var name in Vr) items.Add(new(game, "ams2-vr-reset", root, name));
            var save = Path.Combine(root, "savegame");
            if (Directory.Exists(save))
            {
                ScopedConfigurationRepair.CheckPath(root, "savegame");
                foreach (var dir in Directory.EnumerateDirectories(save))
                {
                    var account = Path.GetFileName(dir);
                    if (!Regex.IsMatch(account, @"\A[0-9]+\z")) continue;
                    foreach (var name in Saves)
                        items.Add(new(game, name == Saves[0] ? "ams2-default-profile-reset" : "ams2-controller-reset",
                            save, Path.Combine(account, "automobilista 2", "profiles", name)));
                }
            }
        }
        if (game == GameKind.AssettoCorsaCompetizione)
        {
            var local = localAppData ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (Path.IsPathFullyQualified(local))
                items.Add(new(game, "acc-game-user-settings-reset",
                    Path.Combine(local, "AC2", "Saved", "Config", "WindowsNoEditor"), "GameUserSettings.ini"));
        }
        if (game == GameKind.RaceRoom)
        {
            var fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents");
            foreach (var d in new[] { docs, documents ?? fallback }.Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var parent = Path.Combine(d, "My Games", "SimBin");
                foreach (var name in new[] { Room, Room + " Install 2", Room + " Install 3" })
                {
                    var root = Path.Combine(parent, name);
                    if (!Directory.Exists(root) && !Directory.Exists(root + Backup)) continue;
                    items.Add(new(game, "raceroom-profile-reset", parent, name, true));
                    items.Add(new(game, "raceroom-graphics-reset", parent, Path.Combine(name,"UserData","graphics_options.xml")));
                    items.Add(new(game, "raceroom-shader-reset", parent, Path.Combine(name,"UserData","ShaderCache.bin")));
                    items.Add(new(game, "raceroom-browser-reset", parent, Path.Combine(name,"BrowserData"), true));
                }
            }
        }
        return items.ToArray();
    }

    private static Target[] Available(GameKind game, string? documents = null)
    {
        try { return Targets(game, documents); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { return []; }
    }

    public static IEnumerable<ConfigurationRepairOption> OptionsFor(GameKind game)
    {
        foreach (var t in Available(game))
        {
            if (t.Exists(Backup)) yield return t.Option(true);
            else if (t.Id != Error3 && t.Exists("")) yield return t.Option(false);
        }
    }

    public static RepairPlan? FromRequest(GameKind game, string id)
    {
        if (!id.Contains('@')) return null;
        var choice = OptionsFor(game).SingleOrDefault(x => x.Id == id);
        return choice is null ? null : Plan(choice);
    }

    private static RepairPlan Plan(ConfigurationRepairOption choice) => new()
    {
        Id = choice.Id, Game = GameDefinition.Supported.Single(g => g.Kind == choice.Game).DisplayName,
        Title = choice.Title, Summary = choice.Description, RequiresApproval = true, Safety = RepairSafety.Significant,
        EstimatedMinutes = 1, Steps = ["Confirm the active path and close the simulator", "Preserve the original", "Retest before changing anything else"],
        References = RepairKnowledgeBase.ReferencesForPlan(choice.Id.Split('@')[0])
    };

    private static RepairPlan? Selected(Target? t) => t is null || !t.Exists("") || t.Exists(Backup) ? null : Plan(t.Option(false));

    internal static RepairPlan? Error3Plan()
    {
        var plan = Selected(Available(GameKind.IRacing).SingleOrDefault());
        return plan is null ? null : plan with { Title = "Last resort for repeated Loading Error 3",
            Summary = "Only continue if updates, service restart, file verification and checking security software did not fix Error 3. All settings, replays, paints and setups will be moved out of the active profile. " + plan.Summary };
    }

    internal static RepairPlan? RaceRoom(string id, string? documents = null)
    {
        var matches = Available(GameKind.RaceRoom, documents).Where(t => t.Id == id).ToArray();
        return matches.Length == 1 ? Selected(matches[0]) : null;
    }

    internal static RepairPlan? Ams(IEnumerable<string> evidence, string? documents = null)
    {
        var lines = evidence.Where(ProfileLine).Where(Failure).ToArray();
        var names = Names.Where(n => lines.Any(l => Regex.IsMatch(l,
            @"(?<![\w.-])" + Regex.Escape(n) + @"(?![\w.-])", RegexOptions.IgnoreCase))).ToArray();
        if (names.Length != 1 || lines.Any(l => !l.Contains(names[0], StringComparison.OrdinalIgnoreCase)
            || l.Contains("..", StringComparison.Ordinal) || l.Contains('…')
            || Regex.Matches(l, Regex.Escape(names[0]), RegexOptions.IgnoreCase).Count != 1)) return null;
        var candidates = Available(GameKind.Automobilista2, documents).Where(t => Path.GetFileName(t.Name) == names[0]).ToArray();
        if (candidates.Length != 1) return null;
        var target = candidates[0];
        foreach (var line in lines)
        {
            var normalized = line.Replace('\\', '/');
            var index = normalized.IndexOf(names[0], StringComparison.OrdinalIgnoreCase);
            if (Regex.IsMatch(normalized, @"[a-z]:/|//", RegexOptions.IgnoreCase)
                && !normalized.Contains(target.PathName.Replace('\\','/'), StringComparison.OrdinalIgnoreCase)) return null;
            if (index > 0 && normalized[index-1] == '/' && !normalized[..(index+names[0].Length)].EndsWith(
                (Saves.Contains(names[0]) ? "savegame/" : "Automobilista 2/") + target.Name.Replace('\\','/'), StringComparison.OrdinalIgnoreCase)) return null;
        }
        return Selected(target);
    }

    internal static string Execute(GameKind game, string id, CancellationToken token, string? documents = null, string? localAppData = null)
    {
        var restore = id.EndsWith("-restore", StringComparison.Ordinal);
        var target = Targets(game, documents, localAppData).SingleOrDefault(t => t.Key == ScopedConfigurationRepair.BaseId(id))
            ?? throw new IOException("Profile selection changed. Choose the active location in Repair Tools.");
        var active = ScopedConfigurationRepair.CheckPath(target.Root, target.Name);
        var original = ScopedConfigurationRepair.CheckPath(target.Root, target.Name + Backup);
        void Move(string source, string destination)
        {
            if (target.Folder) Directory.Move(source, destination);
            else File.Move(source, destination);
        }
        token.ThrowIfCancellationRequested();
        if (!restore)
        {
            Move(active, original);
            return $"Preserved {original}. Retest after the simulator recreates the item. Use Repair Tools to restore the original.";
        }
        if (!target.Exists(Backup)) throw new IOException("The original backup is missing.");
        var replacement = active + ".PitMedic-replaced-" + Guid.NewGuid().ToString("N");
        var keep = target.Exists("");
        if (keep) Move(active, replacement);
        try
        {
            token.ThrowIfCancellationRequested();
            Move(original, active);
        }
        catch
        {
            if (keep && !target.Exists("")) Move(replacement, active);
            throw;
        }
        return "Restored " + active + (keep ? ". Preserved replacement at " + replacement : ".");
    }
}
