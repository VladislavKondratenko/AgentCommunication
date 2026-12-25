using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Domain.Errors;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Arguments;

public sealed class MessageIdParserTests
{
    private readonly MessageIdParser _parser = new();

    [Fact(DisplayName = "Додатне число читається як id")]
    public void Parse_WhenNumberIsPositive()
    {
        const long expected = 120;

        long id = _parser.Parse("120");

        Assert.Equal(expected, id);
    }

    [Theory(DisplayName = "Нуль, від'ємне, не число й завелике — помилка InvalidInput")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("abc")]
    [InlineData("99999999999999999999")]
    public void Parse_WhenTextIsNotId(string text)
    {
        DomainException exception = Assert.Throws<DomainException>(() => _parser.Parse(text));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
