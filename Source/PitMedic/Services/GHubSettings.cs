using Microsoft.Win32.SafeHandles;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace PitMedic.Services;

internal static class GHubSettings
{
    internal const string Id = "companion-logitech-ghub-settings-save";
    internal const string RestoreId = Id + "-restore";
    private static readonly string[] Names = ["settings.db", "settings.backup"];
    private sealed record State(string Name, string Identity, FileAttributes Flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct Info
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Written;
        public uint Volume, SizeHigh, SizeLow, Links, High, Low;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string file, uint access, uint share, IntPtr security,
        uint mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out Info info);

    private static void CheckWriters()
    {
        foreach (var name in new[] { "lghub", "lghub_agent", "lghub_installer", "lghub_update" })
        {
            var matches = Process.GetProcessesByName(name);
            foreach (var process in matches) process.Dispose();
            if (matches.Length > 0) throw new IOException("Exit G HUB and its agent and let updates finish before continuing.");
        }
    }

    internal static string Run(string id, CancellationToken token)
    {
        var installation = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var exe = ScopedConfigurationRepair.CheckPath(installation, Path.Combine("LGHUB","lghub.exe"));
        if (!File.Exists(exe) || FileVersionInfo.GetVersionInfo(exe).CompanyName?.Contains("Logitech", StringComparison.OrdinalIgnoreCase) != true)
            throw new IOException("Could not verify a Logitech G HUB installation.");
        CheckWriters();
        return Apply(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LGHUB"),
            AppPaths.Repairs, id == RestoreId, token, CheckWriters);
    }

    internal static string Apply(string root, string storage, bool restore, CancellationToken token, Action? check = null)
    {
        var journal = ScopedConfigurationRepair.CheckPath(storage, "ghub-readonly.json");
        var original = restore && File.Exists(journal) && new FileInfo(journal).Length <= 4096
            ? JsonSerializer.Deserialize<State[]>(File.ReadAllBytes(journal)) : null;
        if (restore && (original is not { Length: 1 or 2 } || original.Any(x => !Names.Contains(x.Name) || !x.Flags.HasFlag(FileAttributes.ReadOnly))
            || original.DistinctBy(x => x.Name).Count() != original.Length)) throw new IOException("No valid G HUB attribute backup was found.");
        var opened = new List<SafeFileHandle>();
        var files = new List<(SafeFileHandle Handle, State Before, byte[] Digest)>();
        var changed = new Stack<(SafeFileHandle Handle, FileAttributes Flags)>();
        try
        {
            foreach (var name in Names)
            {
                var expected = original?.SingleOrDefault(x => x.Name == name);
                if (restore && expected is null) continue;
                var path = ScopedConfigurationRepair.CheckPath(root, name);
                if (Directory.Exists(path)) throw new IOException("Unexpected G HUB settings folder.");
                if (!File.Exists(path) && !restore) continue;
                // Request file reads and attribute writes only. Deny data writes, deletion and replacement.
                var handle = CreateFileW(path, 0x80000100, 1, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
                opened.Add(handle);
                if (handle.IsInvalid || !GetFileInformationByHandle(handle, out var info) || info.Links != 1
                    || (info.Attributes & (uint)(FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new IOException("G HUB settings are busy, inaccessible or linked.");
                var identity = $"{info.Volume:X8}-{info.High:X8}-{info.Low:X8}-{info.Created.dwHighDateTime:X8}{info.Created.dwLowDateTime:X8}";
                if (restore && identity != expected!.Identity) throw new IOException("G HUB replaced a settings file. Restore stopped.");
                var flags = File.GetAttributes(handle);
                if (flags.HasFlag(FileAttributes.ReadOnly) == restore) continue;
                files.Add((handle, new(name, identity, flags), Digest(handle)));
            }
            if (files.Count == 0 && !restore) return "No read-only G HUB settings file was found. Nothing changed.";
            if (!restore)
            {
                Directory.CreateDirectory(storage);
                using var stream = new FileStream(journal, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                JsonSerializer.Serialize(stream, files.Select(x => x.Before).ToArray());
                stream.Flush(true);
            }
            foreach (var (handle, before, digest) in files)
            {
                token.ThrowIfCancellationRequested();
                check?.Invoke();
                if (File.GetAttributes(handle) != before.Flags) throw new IOException("Settings attributes changed during repair.");
                var next = (restore ? before.Flags | FileAttributes.ReadOnly : before.Flags & ~FileAttributes.ReadOnly) & ~FileAttributes.Normal;
                if (next == 0) next = FileAttributes.Normal;
                File.SetAttributes(handle, next);
                changed.Push((handle, before.Flags));
                if (File.GetAttributes(handle) != next || !Digest(handle).SequenceEqual(digest))
                    throw new IOException("The G HUB attribute change could not be verified.");
            }
            if (restore) File.Move(journal, journal + "." + Guid.NewGuid().ToString("N"));
            return restore ? "Restored the original read-only flags." :
                "Cleared the read-only flag. Save a harmless preference, restart G HUB and test after sleep. This cannot recover lost settings.";
        }
        catch
        {
            foreach (var item in changed) File.SetAttributes(item.Handle, item.Flags);
            throw;
        }
        finally { foreach (var handle in opened) handle.Dispose(); }
    }

    private static byte[] Digest(SafeFileHandle handle)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[65536];
        long position = 0;
        int read;
        while ((read = RandomAccess.Read(handle, buffer, position)) > 0)
        {
            hash.AppendData(buffer, 0, read);
            position += read;
        }
        return hash.GetHashAndReset();
    }
}
