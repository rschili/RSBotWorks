using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using RSBotWorks.SaneAI;

namespace Wernstrom;

internal sealed record ResearchArticle(string Id, string Title, string Source, string Link, DateTimeOffset Published, string Excerpt);

internal sealed record Research(DateOnly Day, ResearchArticle[] Articles)
{
    internal static readonly Research Empty = new(DateOnly.MinValue, []);
    internal static readonly ToolDefinition DetailsTool = new()
    {
        Name = "research_details",
        Description = "Liefert einen Auszug aus dem Artikel zu einer kürzlich gelesenen Schlagzeile samt Quelle und Link.",
        InputSchema = JsonNode.Parse("""
            {"type":"object","properties":{"id":{"type":"string","description":"ID vor der Schlagzeile"}},"required":["id"]}
            """)!
    };

    internal string Headlines => Articles.Length == 0 ? "" :
        "Kürzlich gelesene Schlagzeilen:\n" + string.Join('\n', Articles.Select(a => $"[{a.Id}] {a.Title}"));

    internal string Details(string arguments)
    {
        using var document = JsonDocument.Parse(arguments);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String
            && Articles.FirstOrDefault(a => a.Id.Equals(id.GetString(), StringComparison.OrdinalIgnoreCase)) is { } article)
            return $"{article.Source}, {article.Published:dd.MM.yyyy}: {article.Title}\n{article.Link}\n{article.Excerpt}";

        return "Dieser Artikel liegt nicht vor.";
    }

    internal Research Rotate(DateOnly today, IEnumerable<ResearchArticle> candidates)
    {
        // Oldest selections come first, regardless of publication date.
        int days = Math.Clamp(today.DayNumber - Day.DayNumber, 0, 3);
        var remaining = Articles.Skip(days * 2).ToList();
        var choices = candidates.Where(a => !Articles.Any(old => old.Id == a.Id || old.Title.Equals(a.Title, StringComparison.OrdinalIgnoreCase)))
            .DistinctBy(a => a.Id).DistinctBy(a => a.Title, StringComparer.OrdinalIgnoreCase).ToArray();
        Random.Shared.Shuffle(choices);
        remaining.AddRange(choices.Take(6 - remaining.Count));
        return new(today, remaining.ToArray());
    }

    private static readonly HashSet<string> Topics = new(StringComparer.OrdinalIgnoreCase)
    {
        "Physics", "Quantum physics", "Lasers", "Robotics", "Biology", "Synthetic biology", "Materials science",
        "Astronomy", "Space", "Neuroscience", "Artificial intelligence"
    };

    internal static IEnumerable<ResearchArticle> ParseFeed(string xml, string source, DateTimeOffset now)
    {
        XNamespace content = "http://purl.org/rss/1.0/modules/content/";
        foreach (var item in XDocument.Parse(xml).Descendants("item"))
        {
            if (!item.Elements("category").Any(c => Topics.Contains(c.Value.Trim())) ||
                !DateTimeOffset.TryParse(item.Element("pubDate")?.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var published) ||
                published < now.AddDays(-14) || published > now ||
                !Uri.TryCreate(item.Element("link")?.Value, UriKind.Absolute, out var link) || link.Scheme != Uri.UriSchemeHttps)
                continue;

            var title = PlainText(item.Element("title")?.Value, 160);
            var excerpt = PlainText(item.Element(content + "encoded")?.Value ?? item.Element("description")?.Value, 1500);
            if (title.Length == 0 || excerpt.Length == 0)
                continue;

            var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(link.AbsoluteUri)))[..6];
            yield return new(id, title, source, link.AbsoluteUri, published, excerpt);
        }
    }

    private static string PlainText(string? html, int limit)
    {
        var text = WebUtility.HtmlDecode(Regex.Replace(html ?? "", "<[^>]*>", " ", RegexOptions.NonBacktracking));
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text.Length <= limit ? text : text[..(limit - 1)].TrimEnd() + "…";
    }
}

internal sealed class ResearchCache(IHttpClientFactory http, ILogger logger)
{
    internal volatile Research Current = Research.Empty;

    internal async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, WernstromService.BotTimeZone).DateTime);
            if (Current.Day != today || Current.Articles.Length < 6)
            {
                try
                {
                    var feeds = await Task.WhenAll(
                        FetchAsync("Ars Technica", "https://feeds.arstechnica.com/arstechnica/science", now, token),
                        FetchAsync("MIT News", "https://news.mit.edu/rss/topic/research", now, token));
                    Current = Current.Rotate(today, feeds.SelectMany(feed => feed));
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Could not update research cache");
                }
            }
            await Task.Delay(TimeSpan.FromHours(1), token);
        }
    }

    private async Task<ResearchArticle[]> FetchAsync(string source, string url, DateTimeOffset now, CancellationToken token)
    {
        try
        {
            using var client = http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            client.MaxResponseContentBufferSize = 1024 * 1024;
            var xml = await client.GetStringAsync(url, token);
            return Research.ParseFeed(xml, source, now).ToArray();
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Could not read research from {Source}", source);
            return [];
        }
    }
}
