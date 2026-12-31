namespace RSBotWorks;

public static class BotEnvironment
{
    public static string Required(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new KeyNotFoundException($"Environment variable {name} is not set");
        return value;
    }
}
