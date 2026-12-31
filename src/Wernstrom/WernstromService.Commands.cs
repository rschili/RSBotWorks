using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;

namespace Wernstrom;

public partial class WernstromService
{

    private List<string> RollCommandNames = new()
    {
        "rnd",
        "roll",
        "rand",
        "random"
    };

    private async Task RegisterCommandsAsync()
    {
        if (_discordClient == null)
            return;

        foreach (var commandName in RollCommandNames)
        {
            var commandBuilder = new SlashCommandBuilder()
                .WithContextTypes(InteractionContextType.Guild, InteractionContextType.PrivateChannel)
                .WithName(commandName)
                .WithDescription("Rolls a random number.")
                .AddOption("range", ApplicationCommandOptionType.String, "One positive number or a range such as 5/10, 5-10 or 5 10.", isRequired: false);
            await _discordClient.CreateGlobalApplicationCommandAsync(commandBuilder.Build()).ConfigureAwait(false);

            Logger.LogInformation("Created slash command: {CommandName}", commandName);
        }
    }

    private async Task SlashCommandExecuted(SocketSlashCommand command)
    {
        try
        {
            string commandName = command.Data.Name;
            if (RollCommandNames.Contains(commandName))
            {
                await RollCommandExecuted(command);
                return;
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "An error occurred while processing a slash command. Name: {Name}, Input was: {Input}", command.CommandName, command.Data.ToString());
            await command.RespondAsync($"Sorry das hat nicht funktioniert.", ephemeral: true).ConfigureAwait(false);
        }
    }

    private async Task RollCommandExecuted(SocketSlashCommand command)
    {
        var input = command.Data.Options.FirstOrDefault(o => o.Name == "range")?.Value?.ToString();
        if (ParseRangeOption(input) is not { } range)
        {
            await command.RespondAsync("Ungültiger Bereich. Beispiele: 20, 5/10, 5-10 oder 5 10.", ephemeral: true);
            return;
        }

        var (lowerBound, upperBound) = range;
        var result = Random.Shared.NextInt64(lowerBound, (long)upperBound + 1);
        await command.RespondAsync($"{MentionUtils.MentionUser(command.User.Id)} rolled a {result} ({lowerBound}-{upperBound})");
    }

    internal static (int LowerBound, int UpperBound)? ParseRangeOption(string? input)
    {
        if (input == null)
            return (1, 100);

        var parts = input.Contains('/') || input.Contains('-')
            ? input.Split(['/', '-'], StringSplitOptions.TrimEntries)
            : input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1 && int.TryParse(parts[0], out var sides) && sides > 0)
            return (1, sides);
        if (parts.Length == 2 && int.TryParse(parts[0], out var min) && int.TryParse(parts[1], out var max)
            && min > 0 && min <= max)
            return (min, max);

        return null;
    }
}
