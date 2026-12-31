using System.Globalization;
using System.Runtime.InteropServices;
using Stoll;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RSBotWorks;
using RSBotWorks.SaneAI;
using RSBotWorks.UniversalAI;
using RSBotWorks.Plugins;

Console.WriteLine($"Current user: {Environment.UserName}");
Console.WriteLine("Loading config...");
var config = Config.LoadFromEnvFile();

SetGermanCulture();

string dbPath = config.SqliteDbPath;
string dbDirectory = Path.GetDirectoryName(dbPath) ?? throw new InvalidOperationException("Database path is invalid or null.");
if (!Directory.Exists(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

var services = new ServiceCollection();
services.AddLogging(logBuilder => logBuilder.SetupLogging(config));
services.AddHttpClient();
using var serviceProvider = services.BuildServiceProvider();

var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

var executor = new DefaultHttpExecutor(httpClientFactory);
var aiClient = new OpenRouterClient(config.OpenRouterApiKey, executor);

using var shutdown = new CancellationTokenSource();
var observatory = new Observatory(httpClientFactory, serviceProvider.GetRequiredService<ILogger<Observatory>>(), TimeProvider.System, shutdown.Token);
List<LocalFunction> functions = [.. LocalFunction.FromObject(observatory)];
WeatherPlugin weatherPlugin = new(httpClientFactory, serviceProvider.GetRequiredService<ILogger<WeatherPlugin>>(),
    new WeatherPluginConfig() { ApiKey = config.OpenWeatherMapApiKey });
functions.AddRange(LocalFunction.FromObject(weatherPlugin));

/*NewsPlugin newsPlugin = new(httpClientFactory, serviceProvider.GetRequiredService<ILogger<NewsPlugin>>());
functions.AddRange(LocalFunction.FromObject(newsPlugin));*/

TextPlugin textPlugin = new();
functions.AddRange(LocalFunction.FromObject(textPlugin));

StollService stoll = new(serviceProvider.GetRequiredService<ILoggerFactory>(),
    config.MatrixUserId, config.MatrixPassword, Path.GetFullPath(Path.Combine(dbDirectory, "matrix-session")), aiClient, functions)
{
    Observatory = observatory
};

ConsoleCancelEventHandler cancelHandler = (_, args) =>
{
    args.Cancel = true;
    shutdown.Cancel();
};
Console.CancelKeyPress += cancelHandler;
// Docker normally stops containers with SIGTERM, not Ctrl+C.
using var sigterm = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
{
    context.Cancel = true;
    shutdown.Cancel();
});
var observations = observatory.RunAsync();
try
{
    await stoll.ExecuteAsync(shutdown.Token).ConfigureAwait(false);
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
    // Normal shutdown.
}
catch (Exception ex)
{
    Console.WriteLine("Critical error during execution. The application will terminate. " + ex.Message);
    throw;
}
finally
{
    Console.CancelKeyPress -= cancelHandler;
    await shutdown.CancelAsync();
    await observations;
}


static void SetGermanCulture()
{
    var cultureInfo = new CultureInfo("de-DE");
    CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
    CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
    Console.WriteLine($"Current culture: {CultureInfo.CurrentCulture.Name}");
}

public static class BuilderExtensions
{
    public static ILoggingBuilder SetupLogging(this ILoggingBuilder builder, Config config)
    {
        builder.ClearProviders();
        builder.AddSimpleConsole(options =>
        {
            options.IncludeScopes = true;
            options.SingleLine = false;
            options.TimestampFormat = "HH:mm:ss ";
            options.ColorBehavior = Microsoft.Extensions.Logging.Console.LoggerColorBehavior.Enabled;
        });
        builder.AddFilter(typeof(WeatherPlugin).FullName, LogLevel.Information);
        builder.AddFilter(typeof(NewsPlugin).FullName, LogLevel.Information);
        builder.AddFilter(typeof(HomeAssistantPlugin).FullName, LogLevel.Information);
        builder.AddFilter("System.Net.Http", LogLevel.Warning);
        builder.AddFilter(typeof(StollService).FullName, LogLevel.Information);
        builder.AddFilter($"{typeof(StollService).FullName}.Matrix", LogLevel.Warning);
        builder.SetMinimumLevel(LogLevel.Warning);
        builder.AddSeq(config.SeqUrl, config.SeqApiKey);
        return builder;
    }
}