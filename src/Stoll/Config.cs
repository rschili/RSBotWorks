using static RSBotWorks.BotEnvironment;

namespace Stoll;

public class Config
{
    public string OpenRouterApiKey { get; } = Required("OPENROUTER_API_KEY");
    public string MatrixUserId { get; } = Required("MATRIX_USER_ID");
    public string MatrixPassword { get; } = Required("MATRIX_PASSWORD");
    public string SeqApiKey { get; } = Required("SEQ_API_KEY");
    public string SeqUrl { get; } = Required("SEQ_URL");
    public string SqliteDbPath { get; } = Required("SQLITE_DB_PATH");
    public string OpenWeatherMapApiKey { get; } = Required("OPENWEATHERMAP_API_KEY");

    private Config() { }

    public static Config LoadFromEnvFile()
    {
        DotNetEnv.Env.TraversePath().Load();
        return new Config();
    }
}
