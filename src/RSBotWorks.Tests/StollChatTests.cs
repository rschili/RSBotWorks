using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using RSBotWorks.SaneAI;
using Stoll;

namespace RSBotWorks.Tests;

public class StollChatTests
{
    private static StollService CreateService() => new(NullLoggerFactory.Instance, "@stoll:example.org", "test", "session",
        new OpenRouterClient("test", Substitute.For<IHttpExecutor>()), []);

    [Test]
    [Arguments("<NO_RESPONSE>", true)]
    [Arguments(" \n<NO_RESPONSE>\t", true)]
    [Arguments("<no_response>", false)]
    [Arguments("Was heißt <NO_RESPONSE>?", false)]
    [Arguments("<NO_RESPONSE> Keine Ahnung.", false)]
    public async Task IsNoResponse_RequiresExactTrimmedMarker(string text, bool expected)
    {
        await Assert.That(StollService.IsNoResponse(text)).IsEqualTo(expected);
    }

    [Test]
    public async Task ComposeChatRequest_ShowsHiddenCountOnceBeforeTheSameMessageAcrossTurns()
    {
        var service = CreateService();
        var now = new DateTimeOffset(2026, 7, 1, 12, 30, 0, TimeSpan.Zero);
        service.IncrementHiddenCount("room");
        service.IncrementHiddenCount("room");

        var first = service.ComposeChatRequest("room", "Alice", "Hallo Stoll", now).BuildJsonObject()["messages"]!.AsArray();
        await Assert.That(first.Count).IsEqualTo(3);
        await Assert.That(first[1]!["content"]!.GetValue<string>()).IsEqualTo("(2 messages hidden)");
        await Assert.That(first[2]!["content"]!.GetValue<string>()).IsEqualTo("[jetzt: Mittwoch, 1. Juli 2026, 14:30 Uhr (Berlin)] [[Alice]]: Hallo Stoll");

        service.StoreMessageHistory("room", "Alice", "Hallo Stoll", now, "Moin!");
        var next = service.ComposeChatRequest("room", "Bob", "Stoll?", now.AddMinutes(5)).BuildJsonObject()["messages"]!.AsArray();
        await Assert.That(next.Count).IsEqualTo(5);
        await Assert.That(next[1]!["content"]!.GetValue<string>()).IsEqualTo("(2 messages hidden)");
        await Assert.That(next[2]!["content"]!.GetValue<string>()).IsEqualTo("[5m ago] [[Alice]]: Hallo Stoll");
        await Assert.That(next[3]!["content"]!.GetValue<string>()).IsEqualTo("Moin!");
        await Assert.That(next[4]!["content"]!.GetValue<string>()).IsEqualTo("[jetzt: Mittwoch, 1. Juli 2026, 14:35 Uhr (Berlin)] [[Bob]]: Stoll?");
    }

    [Test]
    public async Task ComposeChatRequest_UsesBerlinDateAcrossYearBoundaryOnlyOnCurrentMessage()
    {
        var service = CreateService();
        var now = new DateTimeOffset(2025, 12, 31, 23, 30, 0, TimeSpan.Zero);
        var messages = service.ComposeChatRequest("room", "Alice", "Stoll?", now).BuildJsonObject()["messages"]!.AsArray();

        await Assert.That(messages.Count).IsEqualTo(2);
        await Assert.That(messages[0]!["content"]!.GetValue<string>()).DoesNotContain("2026");
        await Assert.That(messages[0]!["content"]!.GetValue<string>()).DoesNotContain("!fefe");
        await Assert.That(messages[1]!["content"]!.GetValue<string>()).IsEqualTo("[jetzt: Donnerstag, 1. Januar 2026, 00:30 Uhr (Berlin)] [[Alice]]: Stoll?");
    }
}
