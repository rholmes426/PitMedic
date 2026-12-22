using Microsoft.Win32;

namespace PitMedic.Services;

public static class IRacingLocator
{
    public static string? FindRoot()
    {
        foreach (var candidate in DirectCandidates())
            if (LooksLikeIRacing(candidate)) return candidate;

        foreach (var library in SteamLibraryLocator.GetLibraries())
        {
            var candidate = Path.Combine(library, "steamapps", "common", "iRacing");
            if (LooksLikeIRacing(candidate)) return candidate;
        }
        return null;
    }

    public static bool IsSteamInstall(string root)
    {
        try
        {
            var full = Path.GetFullPath(root);
            return SteamLibraryLocator.GetLibraries().Any(l =>
                full.StartsWith(Path.GetFullPath(Path.Combine(l, "steamapps", "common")) + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase));
        }
        catch { return root.Contains("steamapps", StringComparison.OrdinalIgnoreCase); }
    }

    // Elevated content operations use the machine-installed service as the
    // authority for the root. Per-user registry hints cannot establish it.
    public static string? VerifiedDirectRoot() => VerifiedServiceRoot(false);
    public static string? VerifiedSteamRoot() => VerifiedServiceRoot(true);
    public static string? VerifiedServiceRoot(bool? steam = null)
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var service = machine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\iRacingService");
            var command = Environment.ExpandEnvironmentVariables(service?.GetValue("ImagePath") as string ?? "");
            var match = System.Text.RegularExpressions.Regex.Match(command,
                @"^\s*""?(?<exe>[a-z]:\\[^""]+?\\iRacingService64\.exe)(?:""|\s|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!match.Success) return null;
            var root = Path.GetDirectoryName(Path.GetFullPath(match.Groups["exe"].Value))!;
            var installedBySteam = IsSteamInstall(root);
            if (steam.HasValue && installedBySteam != steam.Value) return null;
            if (installedBySteam)
            {
                if (!Path.GetFileName(root).Equals("iRacing", StringComparison.OrdinalIgnoreCase)
                    || !root.Equals(FindRoot(), StringComparison.OrdinalIgnoreCase)
                    || !Path.GetFileName(Path.GetDirectoryName(root))!.Equals("common", StringComparison.OrdinalIgnoreCase)
                    || !File.Exists(ScopedConfigurationRepair.CheckPath(root, "iRacingService64.exe"))
                    || !File.Exists(ScopedConfigurationRepair.CheckPath(Directory.GetParent(root)!.Parent!.FullName, "appmanifest_266410.acf"))) return null;
                return root;
            }
            if (root.Split(Path.DirectorySeparatorChar).Contains("steamapps", StringComparer.OrdinalIgnoreCase)) return null;
            // Start the existing vendor updater only in a machine-managed Program Files installation.
            var managed = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
                .Select(Environment.GetFolderPath).Where(p => !string.IsNullOrEmpty(p))
                .Any(p => root.StartsWith(Path.TrimEndingDirectorySeparator(p) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (!managed || !root.Equals(FindRoot(), StringComparison.OrdinalIgnoreCase)) return null;
            var serviceFile = ScopedConfigurationRepair.CheckPath(root, "iRacingService64.exe");
            return File.Exists(serviceFile) && new[] { "iRacingUpdater.exe", Path.Combine("updater", "iRacingUpdater.exe") }
                .Any(name => File.Exists(ScopedConfigurationRepair.CheckPath(root, name))) ? root : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { return null; }
    }

    private static IReadOnlyList<string> DirectCandidates()
    {
        var result = new List<string>();
        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        result.Add(Path.Combine(pf86, "iRacing"));
        result.Add(Path.Combine(pf, "iRacing"));

        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                foreach (var subPath in new[]
                {
                    @"SOFTWARE\iRacing.com\iRacing.com Simulator",
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\iRacing.com Race Simulation"
                })
                {
                    using var key = baseKey.OpenSubKey(subPath);
                    var value = key?.GetValue("InstallLocation")?.ToString();
                    if (!string.IsNullOrWhiteSpace(value)) result.Add(value.TrimEnd('\\', '/'));
                }
            }
            catch { }
        }
        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool LooksLikeIRacing(string path)
    {
        try
        {
            return Directory.Exists(path)
                && (File.Exists(Path.Combine(path, "iRacingService64.exe"))
                    || File.Exists(Path.Combine(path, "Start_iRacingService.bat"))
                    || File.Exists(Path.Combine(path, "UI", "iRacingUI.exe")));
        }
        catch { return false; }
    }
}
