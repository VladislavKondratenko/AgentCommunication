using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Domain.Errors;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Arguments;

public sealed class ArgumentParserTests
{
    private const string Title = "--title";
    private const string Path = "--path";
    private const string Force = "--force";
    private const string First = "first";
    private const string Second = "second";
    private const string Id = "12";

    private static readonly ArgumentSchema Schema = new()
    {
        Options =
        [
            new() { Name = Title, Kind = OptionKind.Single, IsRequired = true },
            new() { Name = Path, Kind = OptionKind.Repeatable },
            new() { Name = Force, Kind = OptionKind.Flag },
        ],
        Positionals = ["id"],
    };

    private readonly ArgumentParser _parser = new();

    [Fact(DisplayName = "Повторюваний параметр збирає значення за порядком, прапорець не забирає наступне слово")]
    public void Parse_WhenArgumentsAreValid()
    {
        string[] expectedPaths = [First, Second];
        string[] arguments = [Force, Id, Title, First, Path, First, $"{Path}={Second}"];

        ParsedArguments parsed = _parser.Parse(arguments, Schema);

        IReadOnlyList<string> paths = parsed.GetValues(Path);
        string title = parsed.GetValue(Title);
        bool hasForce = parsed.HasOption(Force);
        Assert.Equal(expectedPaths, paths);
        Assert.Equal(First, title);
        Assert.True(hasForce);
        Assert.Equal([Id], parsed.Positionals);
    }

    [Fact(DisplayName = "Після «--» значення може починатися з «--»")]
    public void Parse_WhenTerminatorIsUsed()
    {
        const string dashedValue = "--not-an-option";

        ParsedArguments parsed = _parser.Parse([Title, First, "--", dashedValue], Schema);

        Assert.Equal([dashedValue], parsed.Positionals);
    }

    [Theory(DisplayName = "Неправильні аргументи — помилка InvalidInput")]
    [InlineData(Id)]
    [InlineData(Id, Title)]
    [InlineData(Id, Title, Force)]
    [InlineData(Id, Title, First, Title, Second)]
    [InlineData(Id, Title, First, "--unknown")]
    [InlineData(Id, Title, First, "--force=yes")]
    [InlineData(Title, First)]
    [InlineData(Id, Second, Title, First)]
    public void Parse_WhenArgumentsAreInvalid(params string[] arguments)
    {
        DomainException exception = Assert.Throws<DomainException>(() => _parser.Parse(arguments, Schema));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
