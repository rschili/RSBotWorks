using System.Text.Json;
using Wernstrom;

namespace RSBotWorks.Tests;

public class WernstromResearchTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 16, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.Date);

    [Test]
    public async Task Feed_KeepsRecentMatchingStoriesAndSeparatesDetailsFromHeadlines()
    {
        var xml = $"""
            <rss xmlns:content="http://purl.org/rss/1.0/modules/content/"><channel>
              <item><title>Fish &amp; lasers</title><link>https://example.org/lasers</link>
                <category>Science</category><category>PHYSICS</category><pubDate>Thu, 31 Dec 2026 10:00:00 -0500</pubDate>
                <content:encoded><![CDATA[<p>Neon tetras &amp; light.</p>{new string('x', 2000)}]]></content:encoded>
              </item>
              <item><title>Unrelated</title><link>https://example.org/policy</link><category>Science policy</category>
                <pubDate>Wed, 30 Dec 2026 15:00:00 +0000</pubDate><description>Policy</description></item>
              <item><title>Old</title><link>https://example.org/old</link><category>Lasers</category>
                <pubDate>Tue, 01 Dec 2026 15:00:00 +0000</pubDate><description>Lasers</description></item>
            </channel></rss>
            """;
        var article = Research.ParseFeed(xml, "Science", Now).Single();
        var reading = new Research(Today, [article]);
        await Assert.That(reading.Headlines).IsEqualTo($"Kürzlich gelesene Schlagzeilen:\n[{article.Id}] Fish & lasers");
        await Assert.That(article.Excerpt.Length).IsEqualTo(1500);
        var details = reading.Details(JsonSerializer.Serialize(new { id = article.Id }));
        await Assert.That(details).Contains("Neon tetras & light.");
        await Assert.That(details).Contains("https://example.org/lasers");
    }

    [Test]
    public async Task Rotation_KeepsTheSameSelectionUntilTheNextDayThenReplacesTheOldestPair()
    {
        var articles = Enumerable.Range(1, 8).Select(i => new ResearchArticle($"id{i}", $"Title {i}", "Science",
            $"https://example.org/{i}", Now, "Details")).ToArray();
        var first = Research.Empty.Rotate(Today, articles[..6]);
        await Assert.That(first.Rotate(Today, articles).Headlines).IsEqualTo(first.Headlines);

        var next = first.Rotate(Today.AddDays(1), articles.Concat(articles));
        await Assert.That(next.Articles.Length).IsEqualTo(6);
        await Assert.That(next.Articles.Take(4).SequenceEqual(first.Articles.Skip(2))).IsTrue();
        await Assert.That(next.Articles.TakeLast(2).ToHashSet().SetEquals(articles[6..])).IsTrue();
        var args = JsonSerializer.Serialize(new { id = first.Articles[0].Id });
        await Assert.That(next.Details(args)).IsEqualTo("Dieser Artikel liegt nicht vor.");
        await Assert.That(first.Details(args)).Contains("Details");
    }

    [Test]
    public async Task Rotation_ExpiresArticlesEvenWhenBothFeedsAreUnavailable()
    {
        var article = new ResearchArticle("abc", "Title", "Science", "https://example.org", Now, "Details");
        var old = new Research(Today.AddDays(-3), [article]);
        await Assert.That(old.Rotate(Today, []).Headlines).IsEqualTo("");
    }
}
