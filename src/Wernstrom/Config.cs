using static RSBotWorks.BotEnvironment;

namespace Wernstrom;

public interface IConfig
{
    string OpenRouterApiKey { get; }
    string DiscordToken { get; }
    string SeqApiKey { get; }
    string SeqUrl { get; }
    string OpenWeatherMapApiKey { get; }
    ulong? DiscordBrueckeId { get; }
}

public class Config : IConfig
{
    public string OpenRouterApiKey { get; } = Required("OPENROUTER_API_KEY");
    public string DiscordToken { get; } = Required("DISCORD_TOKEN");
    public string SeqApiKey { get; } = Required("SEQ_API_KEY");
    public string SeqUrl { get; } = Required("SEQ_URL");
    public string OpenWeatherMapApiKey { get; } = Required("OPENWEATHERMAP_API_KEY");
    public ulong? DiscordBrueckeId { get; }

    private Config()
    {
        var channelId = Environment.GetEnvironmentVariable("DISCORD_BRUECKE_ID");
        if (!string.IsNullOrWhiteSpace(channelId))
            DiscordBrueckeId = ulong.Parse(channelId);
    }

    public static Config LoadFromEnvFile()
    {
        DotNetEnv.Env.TraversePath().Load();
        return new Config();
    }
}
