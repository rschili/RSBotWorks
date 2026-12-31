using Wernstrom;

namespace RSBotWorks.Tests;

public class WernstromCommandsTests
{
    [Test]
    [Arguments(null, 1, 100)]
    [Arguments("6", 1, 6)]
    [Arguments("5/10", 5, 10)]
    [Arguments(" 5 - 10 ", 5, 10)]
    [Arguments("5  10", 5, 10)]
    [Arguments("7/7", 7, 7)]
    [Arguments("2147483647", 1, int.MaxValue)]
    public async Task ParseRangeOption_UsesDefaultOnlyWhenOmitted(string? input, int lower, int upper)
    {
        var range = WernstromService.ParseRangeOption(input);
        await Assert.That(range?.LowerBound).IsEqualTo(lower);
        await Assert.That(range?.UpperBound).IsEqualTo(upper);
    }

    [Test]
    [Arguments(" ")]
    [Arguments("-5")]
    [Arguments("0")]
    [Arguments("10/5")]
    [Arguments("1/2/3")]
    [Arguments("1--2")]
    [Arguments("2147483648")]
    public async Task ParseRangeOption_RejectsInvalidInput(string input)
    {
        await Assert.That(WernstromService.ParseRangeOption(input)).IsNull();
    }
}
