using System.Runtime.InteropServices;

namespace PitMedic.Services;

public static class UserConfigurationLocations
{
    // FOLDERID_SavedGames, resolved by Windows so folder redirection is honored.
    public static string AceSavedGamesRoot()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        var id = new Guid("4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4");
        var result = SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var pointer);
        try
        {
            if (result != 0) Marshal.ThrowExceptionForHR(result);
            var path = Marshal.PtrToStringUni(pointer);
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
                throw new DirectoryNotFoundException("Windows did not identify the active Saved Games folder.");
            return Path.Combine(path, "ACE");
        }
        finally { if (pointer != IntPtr.Zero) Marshal.FreeCoTaskMem(pointer); }
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
}
