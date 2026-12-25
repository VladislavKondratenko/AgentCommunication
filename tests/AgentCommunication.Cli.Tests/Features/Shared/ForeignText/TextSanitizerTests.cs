using AgentCommunication.Cli.Features.Shared.ForeignText;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.ForeignText;

public sealed class TextSanitizerTests
{
    private readonly TextSanitizer _sanitizer = new();

    [Theory(DisplayName = "Керівні й невидимі символи зникають, розриви рядків зводяться до одного вигляду")]
    [InlineData("a\u001b[31mb", "a[31mb")]
    [InlineData("a\u0000\u0007b", "ab")]
    [InlineData("a\u202eb\u200bc", "abc")]
    [InlineData("a\U000E0041b", "ab")]
    [InlineData("a\r\nb\rc\u2028d\u2029e\u0085f", "a\nb\nc\nd\ne\nf")]
    [InlineData("a\tb", "a b")]
    public void RemoveControlCharacters_WhenTextIsUnsafe(string text, string expected)
    {
        string clean = _sanitizer.RemoveControlCharacters(text);

        Assert.Equal(expected, clean);
    }

    [Fact(DisplayName = "Кирилиця й емодзі лишаються без змін")]
    public void RemoveControlCharacters_WhenTextIsPlain()
    {
        const string text = "🤖 Беру: вихід із сім'ї ❤️";

        string clean = _sanitizer.RemoveControlCharacters(text);

        Assert.Equal(text, clean);
    }
}
