using System.Text.RegularExpressions;
using PitMedic.Models;

namespace PitMedic.Services;

internal static class ChampionshipSavePolicy
{
    public const string RepairId = "ams2-championship-reset";
    private const string RelativePattern = @"[0-9]+/automobilista 2/(?:singlechamps|championship)/(?:[a-z0-9_-]+)?\.sav";
    private static readonly Regex SavePath = new(@"\bsavegame/(?<file>" + RelativePattern + @")(?=$|[\s'""\]\):,])", RegexOptions.IgnoreCase);
    public static bool IsAllowed(string name) => Regex.IsMatch(name, @"\A" + RelativePattern + @"\z", RegexOptions.IgnoreCase);
    public static bool IsFailure(string line) =>
        Regex.IsMatch(line, @"\b(?:failed|failure|corrupt(?:ed)?|invalid|unreadable|cannot|unable)\b", RegexOptions.IgnoreCase)
        && SavePath.IsMatch(line.Replace('\\', '/'));

    public static RepairPlan? FromEvidence(IEnumerable<string> lines)
    {
        var targets = lines.Where(IsFailure).SelectMany(line => SavePath.Matches(line.Replace('\\', '/')))
            .Select(m => m.Groups["file"].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (targets.Length != 1) return null;
        var plan = ScopedConfigurationRepair.CreatePlan(GameKind.Automobilista2, RepairId)!;
        return plan with { AffectedContentRelativePaths = targets, Summary = $"Back up and isolate the implicated championship save {targets[0]}. Other slots remain active. Reopen Championship to retest. Restore is available." };
    }

    public static string BlankSave(string root)
    {
        var profiles = Directory.EnumerateDirectories(root)
            .Where(path => Regex.IsMatch(Path.GetFileName(path), @"\A[0-9]+\z")).Take(2).ToArray();
        if (profiles.Length != 1) throw new InvalidDataException("The active AMS2 profile could not be identified uniquely.");
        var id = Path.GetFileName(profiles[0]);
        var candidates = new[] { $"{id}/automobilista 2/singlechamps/.sav", $"{id}/automobilista 2/championship/.sav" }
            .Where(name => File.Exists(ScopedConfigurationRepair.CheckPath(root, name))).ToArray();
        if (candidates.Length != 1) throw new InvalidDataException("A unique blank-named championship save was not found. No save was changed.");
        return candidates[0];
    }
}
