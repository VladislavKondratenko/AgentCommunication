using AgentCommunication.Telegram.Gateway;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class FileNameBuilderTests
{
    private const int MaximumLength = 100;
    private const int StartLength = 69;
    private const int EndLength = 30;
    private const string Extension = ".exe";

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

    [Fact(DisplayName = "Довга назва лишає початок і кінець: розширення видно, а разом не більше 100 символів")]
    public void BuildName_WhenNameIsLong()
    {
        string exact = new('a', MaximumLength);
        string start = new('a', StartLength);
        string end = Extension.PadLeft(EndLength, 'b');

        string? kept = FileNameBuilder.BuildName(exact);
        string? cut = FileNameBuilder.BuildName($"{exact}{end}");

        Assert.Equal(exact, kept);
        Assert.Equal($"{start}…{end}", cut);
        Assert.Equal(MaximumLength, cut?.Length);
    }

    [Fact(DisplayName = "Емодзі на обох межах вирізаного не ділиться навпіл")]
    public void BuildName_WhenEmojiIsAtCut()
    {
        string start = new('a', StartLength - 1);
        string middle = new('m', MaximumLength);
        string end = Extension.PadLeft(EndLength - 1, 'b');

        string? cut = FileNameBuilder.BuildName($"{start}😀{middle}😀{end}");

        Assert.Equal($"{start}…{end}", cut);
    }
}
