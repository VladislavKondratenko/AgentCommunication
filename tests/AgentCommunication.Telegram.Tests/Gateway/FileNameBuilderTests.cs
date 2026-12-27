using AgentCommunication.Telegram.Gateway;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class FileNameBuilderTests
{
    private const int MaximumLength = 100;

    [Theory(DisplayName = "Лишається тільки видиме: без керівних символів, розривів рядка, зміни напрямку й нульової ширини")]
    [InlineData(".env", ".env")]
    [InlineData("  план робіт.md ", "план робіт.md")]
    [InlineData("a\r\nb\tc\u001b.txt", "abc.txt")]
    [InlineData("a\u2028b\u2029c\u0085.txt", "abc.txt")]
    [InlineData("report\u202Etxt.exe", "reporttxt.exe")]
    [InlineData("a\u200Bb\uFEFFc\u2066.txt", "abc.txt")]
    [InlineData("../../.ssh/config", "../../.ssh/config")]
    public void BuildName_WhenNameIsForeign(string source, string expected)
    {
        string? name = FileNameBuilder.BuildName(source);

        Assert.Equal(expected, name);
    }

    [Theory(DisplayName = "Показувати нічого — null")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \u200B\n ")]
    public void BuildName_WhenNothingIsLeft(string? source)
    {
        string? name = FileNameBuilder.BuildName(source);

        Assert.Null(name);
    }

    [Fact(DisplayName = "Довга назва обрізається до 100 символів, а емодзі на межі не ділиться навпіл")]
    public void BuildName_WhenNameIsLong()
    {
        string exact = new('a', MaximumLength);
        string beforeEmoji = new('a', MaximumLength - 1);

        string? kept = FileNameBuilder.BuildName(exact);
        string? cut = FileNameBuilder.BuildName($"{exact}b");
        string? cutAtEmoji = FileNameBuilder.BuildName($"{beforeEmoji}😀");

        Assert.Equal(exact, kept);
        Assert.Equal(exact, cut);
        Assert.Equal(beforeEmoji, cutAtEmoji);
    }
}
