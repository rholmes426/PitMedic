using System.Net.Http;
using System.Security.Cryptography;

namespace PitMedic.Services;

// Installation stays under the user's control; retain a verified read handle through launch.
internal sealed class UpdatePackage
{
    private const long MaximumBytes = 300L * 1024 * 1024;
    private readonly Action<string, string> _verifySignature;
    private readonly string _directory;

    public UpdatePackage() : this(Path.Combine(AppPaths.Root, "Updates"),
        AuthenticodeVerifier.VerifyTrustedPitMedicInstaller) { }

    internal UpdatePackage(string directory, Action<string, string> verifySignature)
    {
        _directory = directory;
        _verifySignature = verifySignature;
    }

    private string Installer(AvailableUpdate update) =>
        Path.Combine(_directory, $"PitMedic-Setup-x64-{Version.Parse(update.Version)}.exe");

    public async Task PrepareAsync(AvailableUpdate update, IProgress<int> progress, CancellationToken token)
    {
        using var client = new HttpClient();
        await PrepareAsync(client, update, progress, token).ConfigureAwait(false);
    }

    internal async Task PrepareAsync(HttpClient client, AvailableUpdate update, IProgress<int> progress,
        CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        token = timeout.Token;
        token.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_directory);
        var final = Installer(update);
        CleanOlderFiles(final);
        if (File.Exists(final))
        {
            try
            {
                using var cached = OpenVerified(update, final);
                return;
            }
            catch (InvalidDataException) { File.Delete(final); }
        }

        // The signed file keeps its .exe extension for Windows trust providers.
        var temp = Path.Combine(_directory, $"PitMedic-Setup-x64-{Guid.NewGuid():N}.partial.exe");
        try
        {
            using var response = await client.GetAsync(update.DownloadUri, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var size = response.Content.Headers.ContentLength;
            if (size is <= 0 or > MaximumBytes) throw new InvalidDataException("Invalid installer size.");

            await using (var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                var buffer = new byte[65536];
                long total = 0;
                var lastPercent = -1;
                int count;
                while ((count = await input.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
                {
                    total += count;
                    if (total > MaximumBytes) throw new InvalidDataException("Installer too large.");
                    await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                    if (size is > 0)
                    {
                        var percent = (int)Math.Min(99, 100 * total / size.Value);
                        if (lastPercent != percent) progress.Report(lastPercent = percent);
                    }
                }
                if (total == 0 || (size.HasValue && total != size.Value))
                    throw new InvalidDataException("Incomplete installer.");
            }

            token.ThrowIfCancellationRequested();
            progress.Report(100);
            using (OpenVerified(update, temp)) { }
            token.ThrowIfCancellationRequested();
            File.Move(temp, final, overwrite: true);
        }
        finally
        {
            try { File.Delete(temp); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private void CleanOlderFiles(string current)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_directory, "PitMedic-Setup-x64-*.exe"))
            {
                if (file != current && File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-14))
                    File.Delete(file);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public string VerifiedFile(AvailableUpdate update)
    {
        using var verified = OpenVerifiedInstaller(update);
        return verified.Name;
    }

    internal FileStream OpenVerifiedInstaller(AvailableUpdate update) => OpenVerified(update, Installer(update));

    private FileStream OpenVerified(AvailableUpdate update, string path)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            if (stream.Length is <= 0 or > MaximumBytes ||
                !CryptographicOperations.FixedTimeEquals(SHA256.HashData(stream), Convert.FromHexString(update.Sha256)))
                throw new InvalidDataException("Installer checksum mismatch.");
            _verifySignature(path, "Robert Holmes");
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
