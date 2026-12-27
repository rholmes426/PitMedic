using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using PitMedic;
using PitMedic.Models;
using PitMedic.Services;

internal static class UpdateTests
{
    public static async Task RunAsync()
    {
        foreach (var accepted in new[] { false, true })
        foreach (var enabled in new[] { false, true })
        {
            var settings = new AppSettings();
            Check(!settings.CheckForUpdates && !settings.AutoDownloadEnabled && settings.ShareAnonymousUsage is null,
                "Blank profiles must wait for consent.");
            settings.CompleteFirstRun(accepted, enabled);
            var expected = accepted && enabled;
            Check(settings.CheckForUpdates == expected && settings.ShareAnonymousUsage == expected
                && settings.AutoDownloadEnabled == expected, "Only checking the box and continuing opts in.");
            settings.CompleteFirstRun(true, !expected);
            Check(settings.AutoDownloadEnabled == expected, "Do not overwrite an existing choice.");
        }

        var old = JsonSerializer.Deserialize<AppSettings>("""{"CheckForUpdates":true,"ShareAnonymousUsage":true}""")!;
        Check(old.CheckForUpdates && old.ShareAnonymousUsage == true && !old.AutoDownloadEnabled,
            "An old sharing choice is not download permission.");
        old.SetAutomaticUpdates(false);
        Check(!old.AutoDownloadEnabled && !old.CheckForUpdates && old.ShareAnonymousUsage == false, "Combined opt-out.");

        var bytes = "example installer for offline tests"u8.ToArray();
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        const string version = "1.1.0.3";
        const string root = AppInfo.ProjectUrl + "/releases";
        var feed = new
        {
            schemaVersion = 1, latestVersion = version, title = "PitMedic update",
            downloadUrl = $"{root}/download/v{version}/PitMedic-Setup-x64.exe",
            releaseUrl = $"{root}/tag/v{version}", sha256 = hash
        };
        var server = new TestHandler();
        using var http = new HttpClient(server);
        var store = new SettingsService();
        using var service = new UpdateService(store, http);
        var offers = 0;
        service.UpdateAvailable += _ => offers++;
        await service.CheckAsync(false, default);
        Check(server.Requests == 0, "No background request before consent.");
        foreach (var bad in new[] {
            feed with { sha256 = "" }, feed with { sha256 = new string('g', 64) },
            feed with { releaseUrl = root + "/tag/v0.1.0.0" },
            feed with { downloadUrl = feed.downloadUrl + "?other" },
            feed with { downloadUrl = "https://example.invalid/PitMedic-Setup-x64.exe" },
            feed with { latestVersion = "1.1.0.3/anything" } })
        {
            server.Body = JsonSerializer.SerializeToUtf8Bytes(bad);
            Check((await service.CheckAsync(true, default)).Update is null && offers == 0, "Reject invalid feed.");
        }

        server.Body = JsonSerializer.SerializeToUtf8Bytes(feed);
        var update = (await service.CheckAsync(true, default)).Update!;
        Check(offers == 1 && update.Sha256 == hash && store.Current.ShareAnonymousUsage is null,
            "Manual checks must work without enrolling the user.");
        // A background notification can be enabled independently of the download/usage opt-in.
        var notifyStore = new SettingsService();
        notifyStore.Current.CheckForUpdates = true;
        notifyStore.Current.ShareAnonymousUsage = false;
        var notifyServer = new TestHandler { Body = server.Body };
        using (var notifyHttp = new HttpClient(notifyServer))
        using (var notifications = new UpdateService(notifyStore, notifyHttp,
                   checkInterval: TimeSpan.FromMilliseconds(50)))
        {
            var periodicOffers = 0;
            var repeated = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            notifications.UpdateAvailable += _ =>
            {
                if (Interlocked.Increment(ref periodicOffers) >= 2) repeated.TrySetResult(true);
            };
            notifications.Start();
            await repeated.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Check(!notifyStore.Current.AutoDownloadEnabled && notifyStore.Current.ShareAnonymousUsage == false,
                "Notification-only background checks do not opt in to downloads or usage.");
        }

        service.Dismiss(version);
        store.Current.SetAutomaticUpdates(true);
        await service.CheckAsync(false, default);
        Check(offers == 1, "Dismissed updates must not start a background download.");
        await service.CheckAsync(true, default);
        Check(offers == 2, "Manual checks can retrieve dismissed versions.");

        var folder = Path.Combine(AppPaths.Root, "Updates");
        var verified = 0;
        var package = new UpdatePackage(folder, (path, publisher) =>
        {
            Check(publisher == "Robert Holmes" && File.ReadAllBytes(path).SequenceEqual(bytes), "Publisher and file.");
            verified++;
        });
        var progress = new Progress<int>();
        server.Body = [1, 2, 3];
        await Reject(() => package.PrepareAsync(http, update, progress, default));
        Check(verified == 0 && !Directory.EnumerateFiles(folder).Any(), "Remove incomplete or mismatched downloads.");
        server.Body = bytes;
        var badSigner = new UpdatePackage(folder, (_, _) => throw new InvalidDataException("Untrusted signer."));
        await Reject(() => badSigner.PrepareAsync(http, update, progress, default));
        Check(!Directory.EnumerateFiles(folder).Any(), "Do not keep untrusted files.");
        await package.PrepareAsync(http, update, progress, default);
        var requests = server.Requests;
        await package.PrepareAsync(http, update, progress, default);
        Check(verified == 2 && requests == server.Requests, "Reverify cached bytes without downloading twice.");
        var path = package.VerifiedFile(update);
        using (var held = package.OpenVerifiedInstaller(update))
        {
            Check(held.Name == path && held.Length == bytes.Length,
                "The installer is verified and held open through the launch handoff.");
            if (OperatingSystem.IsWindows())
            {
                var blocked = false;
                try { File.WriteAllText(path, "changed"); }
                catch (IOException) { blocked = true; }
                Check(blocked, "The checked installer cannot be replaced while the launch handle is held.");
            }
        }
        File.WriteAllText(path, "changed");
        await Reject(() => Task.FromResult(package.VerifiedFile(update)));
        await Reject(() => Task.FromResult(package.OpenVerifiedInstaller(update)));
        await package.PrepareAsync(http, update, progress, default);
        Check(File.ReadAllBytes(path).SequenceEqual(bytes), "Replace corrupted cache only after verification.");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        try
        {
            await package.PrepareAsync(http, update, progress, cancel.Token);
            throw new Exception("Canceled downloads must stop.");
        }
        catch (OperationCanceledException) { }
        Console.WriteLine("First-run preferences, manual checks, release feed and verified download tests passed.");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    private static async Task Reject(Func<Task> action)
    {
        try { await action(); }
        catch (InvalidDataException) { return; }
        throw new Exception("An invalid package passed verification.");
    }

    private sealed class TestHandler : HttpMessageHandler
    {
        public int Requests;
        public byte[] Body = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Body) });
        }
    }
}
