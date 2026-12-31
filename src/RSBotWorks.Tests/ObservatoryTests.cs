using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using RSBotWorks.SaneAI;
using RSBotWorks.UniversalAI;
using Stoll;

namespace RSBotWorks.Tests;

public class ObservatoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 11, 55, 0, TimeSpan.Zero);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset NowUtc { get; set; } = Now;
        public override DateTimeOffset GetUtcNow() => NowUtc;
    }

    private sealed class Feeds : HttpMessageHandler, IHttpClientFactory
    {
        private int _calls;
        public int Calls => _calls;
        public bool WindOffline { get; init; }
        public TaskCompletionSource Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            await Ready.Task.WaitAsync(cancellationToken);
            if (WindOffline && request.RequestUri!.AbsolutePath.EndsWith("solar-wind-speed.json"))
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            var body = request.RequestUri!.AbsolutePath switch
            {
                "/earthquakes/feed/v1.0/summary/4.5_day.geojson" => $$$"""
                    {"metadata":{"generated":{{{Now.ToUnixTimeMilliseconds()}}}},"features":[
                      {"properties":{"type":"earthquake","place":"Fiji","mag":4.6,"time":1798677372002},"geometry":{"coordinates":[0,0,626.047]}},
                      {"properties":{"type":"earthquake","place":"Argentina","mag":6,"time":1798636121538},"geometry":{"coordinates":[0,0,186.875]}}
                    ]}
                    """,
                "/app/json/" => """{"Kp":[2.333,9,6],"datetime":["2026-12-31T06:00:00Z","2026-12-31T09:00:00Z","2026-12-31T03:00:00Z"]}""",
                "/products/summary/solar-wind-speed.json" => """[{"proton_speed":616,"time_tag":"2026-12-31T11:33:00Z"}]""",
                "/json/goes/primary/xray-flares-latest.json" => """[{"max_time":"2026-12-31T10:48:00Z","max_class":"C1.3"}]""",
                "/api/rstt/oneday" => """{"properties":{"data":{"year":2026,"month":12,"day":31,"curphase":"Waning Crescent","fracillum":"43%"}}}""",
                "/cad.api" => """{"fields":["dist","cd","v_rel","des"],"data":[["0.00563522936","2027-Jan-03 15:39","7.21655","2026 XP5"]]}""",
                _ => throw new InvalidOperationException()
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        }
    }

    [Test]
    public async Task Refresh_CombinesAllSourcesAndIgnoresUnfinishedPeriods()
    {
        using var feeds = new Feeds();
        feeds.Ready.SetResult();
        var observatory = new Observatory(feeds, NullLogger<Observatory>.Instance, new Clock(), default);
        var tool = LocalFunction.FromObject(observatory).Single();
        await Assert.That(tool.Name).IsEqualTo("refresh_observations");
        using var args = JsonDocument.Parse("{}");
        string text = await tool.ExecuteAsync(args);
        await Assert.That(text.Length).IsLessThanOrEqualTo(Observatory.MaxCharacters);
        await Assert.That(text).Contains("31.12.2026 12:55");
        await Assert.That(text).Contains("Fiji, M4,6, 626 km");
        await Assert.That(text).Contains("Argentina, M6,0, 187 km");
        await Assert.That(text).Contains("Kp 2,33");
        await Assert.That(text).Contains("Kp 6");
        await Assert.That(text).DoesNotContain("Kp 9");
        await Assert.That(text).Contains("616 km/s");
        await Assert.That(text).Contains("11:48 C1.3");
        await Assert.That(text).Contains("abnehmend, 43 %");
        await Assert.That(text).Contains("2026 XP5, Vorbeiflug ca. 03.01., 2,19 Mondentfernungen");
    }

    [Test]
    public async Task Chat_NeverWaitsForRefreshAndOnlyCurrentTurnGetsTheSnapshot()
    {
        using var feeds = new Feeds();
        var clock = new Clock();
        var observatory = new Observatory(feeds, NullLogger<Observatory>.Instance, clock, default);
        var service = new StollService(NullLoggerFactory.Instance, "@stoll:example.org", "test", "session",
            new OpenRouterClient("test", Substitute.For<IHttpExecutor>()), []) { Observatory = observatory };
        string Chat() => service.ComposeChatRequest("room", "Bob", "Stoll?", clock.NowUtc).BuildJsonObject()["messages"]!.ToJsonString();
        await Assert.That(Chat()).DoesNotContain("Beobachtungen,");
        await Assert.That(feeds.Calls).IsEqualTo(0);
        var first = observatory.RefreshAsync();
        var second = observatory.RefreshAsync();
        await Assert.That(Chat()).DoesNotContain("Beobachtungen,");
        feeds.Ready.SetResult();
        await Assert.That(await first).IsEqualTo(await second);
        await observatory.RefreshAsync();
        service.StoreMessageHistory("room", "Alice", "Stoll?", Now, "Ja?");
        await Assert.That(Chat().Split("Beobachtungen,").Length).IsEqualTo(2);
        await Assert.That(feeds.Calls).IsEqualTo(6);
        clock.NowUtc = Now.AddHours(13);
        await Assert.That(Chat()).DoesNotContain("Beobachtungen,");
        await Assert.That(feeds.Calls).IsEqualTo(6);
        await observatory.RefreshAsync();
        await Assert.That(feeds.Calls).IsEqualTo(12);
        await Assert.That(observatory.Briefing!).DoesNotContain("Sonnenwind");
    }

    [Test]
    public async Task BackgroundRefresh_StartsImmediatelyAndPublishesOtherSourcesWhenOneFails()
    {
        using var feeds = new Feeds { WindOffline = true };
        using var shutdown = new CancellationTokenSource();
        feeds.Ready.SetResult();
        var observatory = new Observatory(feeds, NullLogger<Observatory>.Instance, new Clock(), shutdown.Token);
        var worker = observatory.RunAsync();
        await Assert.That(feeds.Calls).IsEqualTo(6);
        var result = await observatory.RefreshAsync();
        await shutdown.CancelAsync();
        await worker;
        await Assert.That(result).Contains("Fiji");
        await Assert.That(result).DoesNotContain("Sonnenwind");
        await Assert.That(feeds.Calls).IsEqualTo(6);
    }

    [Test]
    public async Task Briefing_SkipsOversizedLinesAndNeverTruncatesAReading()
    {
        var text = Observatory.FormatBriefing(Now, [null, new string('x', 50_000), "Kp 5", new string('y', 680)]);
        await Assert.That(text).IsEqualTo("Beobachtungen, Stand 31.12.2026 12:55 (Berlin):\nKp 5");
        await Assert.That(Observatory.FormatBriefing(Now, [null, ""])).IsNull();
    }

    [Test]
    public async Task MissingReadings_AreNotReportedAsQuietConditions()
    {
        using var empty = JsonDocument.Parse("[]");
        using var noData = JsonDocument.Parse("""{"count":0}""");
        using var stale = JsonDocument.Parse("""{"metadata":{"generated":0},"features":[]}""");
        await Assert.That(Observations.Wind(empty.RootElement, Now)).IsNull();
        await Assert.That(Observations.Flare(empty.RootElement, Now)).IsNull();
        await Assert.That(Observations.Asteroid(noData.RootElement, Now)).IsNull();
        await Assert.That(Observations.Earthquakes(stale.RootElement, Now)).IsNull();
    }
}
