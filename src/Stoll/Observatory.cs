using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RSBotWorks.UniversalAI;

namespace Stoll;

internal sealed class Observatory(IHttpClientFactory clients, ILogger<Observatory> logger, TimeProvider clock, CancellationToken stoppingToken)
{
    internal const int MaxCharacters = 700;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(12);
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);
    private readonly SemaphoreSlim _refresh = new(1);
    private DateTimeOffset? _lastAttempt;
    private sealed record Snapshot(DateTimeOffset FetchedAt, string Text);
    private volatile Snapshot? _snapshot;

    public string? Briefing
    {
        get
        {
            var snapshot = _snapshot;
            return snapshot != null && clock.GetUtcNow() - snapshot.FetchedAt < Interval + Cooldown
                ? snapshot.Text : null;
        }
    }

    public async Task RunAsync()
    {
        using var timer = new PeriodicTimer(Interval, clock);
        try
        {
            do
            {
                await RefreshAsync();
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    [LocalFunction("refresh_observations")]
    [Description("Nur bei ausdrücklicher Bitte um die neuesten Daten. Aktualisiert die bisherigen Beobachtungen.")]
    public async Task<string> RefreshAsync()
    {
        await _refresh.WaitAsync(stoppingToken);
        try
        {
            var now = clock.GetUtcNow();
            if (_lastAttempt == null || now - _lastAttempt >= Cooldown)
            {
                _lastAttempt = now;
                var text = await FetchAsync(now);
                _snapshot = text == null ? null : new Snapshot(now, text);
            }
            return Briefing ?? "Keine aktuellen Beobachtungen verfügbar.";
        }
        finally
        {
            _refresh.Release();
        }
    }

    private async Task<string?> FetchAsync(DateTimeOffset now)
    {
        using var client = clients.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);
        client.MaxResponseContentBufferSize = 256 * 1024;
        var version = typeof(Observatory).Assembly.GetName().Version;
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"RSBotWorks-Stoll/{version} (+https://github.com/rschili/RSBotWorks)");

        async Task<string?> ReadAsync(string url, Func<JsonElement, DateTimeOffset, string?> format)
        {
            try
            {
                using var json = JsonDocument.Parse(await client.GetByteArrayAsync(url, stoppingToken));
                return format(json.RootElement, now);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Observation unavailable: {Source}", format.Method.Name);
                return null;
            }
        }

        var lines = await Task.WhenAll(
            ReadAsync("https://earthquake.usgs.gov/earthquakes/feed/v1.0/summary/4.5_day.geojson", Observations.Earthquakes),
            ReadAsync($"https://kp.gfz.de/app/json/?start={now.AddHours(-24):s}Z&end={now:s}Z&index=Kp", Observations.MagneticField),
            ReadAsync("https://services.swpc.noaa.gov/products/summary/solar-wind-speed.json", Observations.Wind),
            ReadAsync("https://services.swpc.noaa.gov/json/goes/primary/xray-flares-latest.json", Observations.Flare),
            ReadAsync($"https://aa.usno.navy.mil/api/rstt/oneday?date={now:yyyy-MM-dd}&coords=0,0&tz=0", Observations.Moon),
            ReadAsync("https://ssd-api.jpl.nasa.gov/cad.api?date-max=%2B7&sort=dist&limit=1&nea=true", Observations.Asteroid));
        return FormatBriefing(now, lines);
    }

    internal static string? FormatBriefing(DateTimeOffset now, IEnumerable<string?> lines)
    {
        var text = new StringBuilder($"Beobachtungen, Stand {Observations.Berlin(now):dd.MM.yyyy HH:mm} (Berlin):");
        int headerLength = text.Length;
        foreach (var line in lines)
            if (!string.IsNullOrEmpty(line) && text.Length + 1 + line.Length <= MaxCharacters)
                text.Append('\n').Append(line);
        return text.Length == headerLength ? null : text.ToString();
    }
}
