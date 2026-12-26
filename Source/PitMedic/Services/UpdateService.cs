using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using PitMedic.Models;

namespace PitMedic.Services;

public sealed record AvailableUpdate(string Version, string Title, Uri DownloadUri, Uri ReleaseUri, string Sha256);

public sealed record UpdateCheckResult(string Message, AvailableUpdate? Update = null);

public sealed class UpdateService : IDisposable
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);
    private const int MaximumManifestBytes = 16_384;
    private const int MaximumVersionLength = 32;
    private const int MaximumTitleLength = 100;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    private readonly SettingsService _settings;
    private readonly HttpClient _httpClient;
    private readonly Uri _manifestUri;
    private readonly TimeSpan _checkInterval;
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private bool _disposed;
    private bool _checksEnabled;
    private bool _downloadsEnabled;
    private int _periodicStarted;

    public event Action<AvailableUpdate>? UpdateAvailable;

    public UpdateService(SettingsService settings, HttpClient? httpClient = null, Uri? manifestUri = null,
        TimeSpan? checkInterval = null)
    {
        _settings = settings;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _manifestUri = manifestUri ?? new Uri(AppInfo.UpdateManifestUrl);
        _checkInterval = checkInterval ?? CheckInterval;
        var current = settings.Current;
        _checksEnabled = current.CheckForUpdates;
        _downloadsEnabled = current.AutoDownloadEnabled;
        _settings.SettingsChanged += OnSettingsChanged;
    }

    public void Start()
    {
        if (_disposed) return;
        var token = _shutdown.Token;
        if (Interlocked.Exchange(ref _periodicStarted, 1) == 0)
            _ = Task.Run(() => RunPeriodicChecksAsync(token), token);
        if (_settings.Current.CheckForUpdates)
            _ = Task.Run(() => CheckAsync(force: false, token), token);
    }

    private async Task RunPeriodicChecksAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(_checkInterval);
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                if (_settings.Current.CheckForUpdates)
                    await CheckAsync(force: false, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    public async Task<UpdateCheckResult> CheckAsync(bool force, CancellationToken cancellationToken)
    {
        if (_disposed) return new UpdateCheckResult("Update checking is unavailable because PitMedic is closing.");

        var gateHeld = false;
        try
        {
            await _checkGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            gateHeld = true;
            if (_disposed) return new UpdateCheckResult("Update checking is unavailable because PitMedic is closing.");
            if (!force && !_settings.Current.CheckForUpdates)
                return new UpdateCheckResult("Automatic update checks are off.");

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            var token = timeout.Token;
            using var request = new HttpRequestMessage(HttpMethod.Get, _manifestUri);
            request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return new UpdateCheckResult($"The update service returned HTTP {(int)response.StatusCode}.");

            var declaredLength = response.Content.Headers.ContentLength;
            if (declaredLength > MaximumManifestBytes)
                return new UpdateCheckResult("The update response was larger than expected.");

            await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var memory = new MemoryStream();
            var buffer = new byte[4096];
            while (true)
            {
                var read = await stream.ReadAsync(buffer, token).ConfigureAwait(false);
                if (read == 0) break;
                if (memory.Length + read > MaximumManifestBytes)
                    return new UpdateCheckResult("The update response was larger than expected.");
                memory.Write(buffer, 0, read);
            }

            memory.Position = 0;
            var manifest = await JsonSerializer.DeserializeAsync<UpdateManifest>(memory, JsonOptions, token).ConfigureAwait(false);
            if (!TryValidateManifest(manifest, out var update, out var validationMessage))
                return new UpdateCheckResult(validationMessage);

            if (!Version.TryParse(AppInfo.Version, out var currentVersion)
                || !Version.TryParse(update.Version, out var availableVersion))
                return new UpdateCheckResult("The update version could not be compared.");

            if (availableVersion <= currentVersion)
                return new UpdateCheckResult($"PitMedic {AppInfo.Version} is up to date.");

            token.ThrowIfCancellationRequested();
            if (force || (_settings.Current.CheckForUpdates && LoadState().DismissedVersion != update.Version))
                UpdateAvailable?.Invoke(update);
            return new UpdateCheckResult($"PitMedic {update.Version} is available.", update);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new UpdateCheckResult("The update check timed out.");
        }
        catch (OperationCanceledException)
        {
            return new UpdateCheckResult("The update check was canceled.");
        }
        catch (Exception ex)
        {
            AppLog.Write($"Update check failed ({ex.GetType().Name}).");
            return new UpdateCheckResult("PitMedic could not reach the update service.");
        }
        finally
        {
            if (gateHeld) _checkGate.Release();
        }
    }

    public void Dismiss(string version)
    {
        var state = LoadState();
        SaveState(state with { DismissedVersion = version });
    }

    private void OnSettingsChanged(AppSettings settings)
    {
        var shouldCheck = settings.CheckForUpdates &&
            (!_checksEnabled || (settings.AutoDownloadEnabled && !_downloadsEnabled));
        _checksEnabled = settings.CheckForUpdates;
        _downloadsEnabled = settings.AutoDownloadEnabled;
        if (shouldCheck) Start();
    }

    private static bool TryValidateManifest(
        UpdateManifest? manifest,
        out AvailableUpdate update,
        out string message)
    {
        update = null!;
        message = "The update response was invalid.";
        if (manifest is null || manifest.SchemaVersion != 1
            || string.IsNullOrWhiteSpace(manifest.LatestVersion)
            || manifest.LatestVersion.Length > MaximumVersionLength
            || !Version.TryParse(manifest.LatestVersion, out var parsedVersion)
            || parsedVersion.Major < 0
            || parsedVersion.Minor < 0
            || parsedVersion.Build < 0
            || parsedVersion.Revision < 0
            || string.IsNullOrWhiteSpace(manifest.Title)
            || manifest.Title.Length > MaximumTitleLength
            || parsedVersion.ToString(4) != manifest.LatestVersion
            || manifest.Sha256 is not { Length: 64 } || !manifest.Sha256.All(Uri.IsHexDigit))
            return false;

        var root = $"{AppInfo.ProjectUrl}/releases";
        var download = $"{root}/download/v{parsedVersion}/PitMedic-Setup-x64.exe";
        var release = $"{root}/tag/v{parsedVersion}";
        if (manifest.DownloadUrl != download || manifest.ReleaseUrl != release) return false;

        update = new AvailableUpdate(manifest.LatestVersion, manifest.Title.Trim(), new Uri(download),
            new Uri(release), manifest.Sha256);
        message = string.Empty;
        return true;
    }

    private static UpdateCheckState LoadState()
    {
        try
        {
            if (!File.Exists(AppPaths.UpdateCheckStateFile)) return new UpdateCheckState(null);
            return JsonSerializer.Deserialize<UpdateCheckState>(File.ReadAllText(AppPaths.UpdateCheckStateFile), JsonOptions)
                ?? new UpdateCheckState(null);
        }
        catch
        {
            return new UpdateCheckState(null);
        }
    }

    private static void SaveState(UpdateCheckState state)
    {
        Directory.CreateDirectory(AppPaths.Root);
        File.WriteAllText(AppPaths.UpdateCheckStateFile, JsonSerializer.Serialize(state, JsonOptions));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _settings.SettingsChanged -= OnSettingsChanged;
        _shutdown.Cancel();
        _httpClient.Dispose();
        _shutdown.Dispose();
    }

    private sealed record UpdateManifest(
        int SchemaVersion,
        string LatestVersion,
        string Title,
        string DownloadUrl,
        string ReleaseUrl,
        string Sha256);

    private sealed record UpdateCheckState(string? DismissedVersion);
}
