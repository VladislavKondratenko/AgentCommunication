using AgentCommunication.Domain.Claims;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class ClaimMessageParserTests
{
    private readonly ClaimMessageParser _parser = new();

    [Fact(DisplayName = "CRLF, зайві пробіли, інший регістр і незнайомі рядки не заважають розбору")]
    public void ParseClaim_WhenTextIsUntidy()
    {
        string text = string.Join(
            "\r\n",
            "",
            "  🤖  БЕРУ :  вихід   учасника ",
            "",
            "привіт усім",
            "ЗОНА:src\\Foo\\ ,, ./web/ ",
            "Гілка : main",
            "Настрій: чудовий",
            "roadmap: 1.3 , 1.4",
            "Контракти:");
        string[] expectedZone = ["src/Foo", "web"];
        string[] expectedItems = ["1.3", "1.4"];

        ClaimDetails? details = _parser.ParseClaim(text);

        Assert.NotNull(details);
        Assert.Equal("вихід учасника", details.Summary);
        Assert.Equal("main", details.Branch);
        Assert.Equal(expectedZone, details.Zone);
        Assert.Equal(expectedItems, details.RoadmapItems);
        Assert.Empty(details.Contracts);
    }

    [Theory(DisplayName = "Текст без позначки, без обов'язкового поля чи довільний — не заявка")]
    [InlineData("")]
    [InlineData("🤖")]
    [InlineData(":::\n:")]
    [InlineData("\ud83e")]
    [InlineData("Беру: суть\nЗона: src\nГілка: main")]
    [InlineData("Дивись: 🤖 Беру: суть\nЗона: src\nГілка: main")]
    [InlineData("🤖 Беру:\nЗона: src\nГілка: main")]
    [InlineData("🤖 Беру: суть\nГілка: main")]
    [InlineData("🤖 Беру: суть\nЗона: ../x\nГілка: main")]
    [InlineData("🤖 Привіт\nБеру: суть\nЗона: src\nГілка: main")]
    public void ParseClaim_WhenTextIsNotClaim(string text)
    {
        ClaimDetails? details = _parser.ParseClaim(text);

        Assert.Null(details);
    }

    [Fact(DisplayName = "Заявка без гілки лишається заявкою з порожньою гілкою")]
    public void ParseClaim_WhenBranchIsMissing()
    {
        const string Text = "🤖 Беру: суть\nЗона: src";

        ClaimDetails? details = _parser.ParseClaim(Text);

        Assert.NotNull(details);
        Assert.Empty(details.Branch);
    }

    [Fact(DisplayName = "Кінцеві маски чужої зони прибрано, решту не змінено")]
    public void ParseClaim_WhenZoneHasMasks()
    {
        const string Text = "🤖 Беру: суть\nЗона: src/Foo/**, web/*, docs/*.md\nГілка: main";
        string[] expectedZone = ["src/Foo", "web", "docs/*.md"];

        ClaimDetails? details = _parser.ParseClaim(Text);

        Assert.NotNull(details);
        Assert.Equal(expectedZone, details.Zone);
    }

    [Fact(DisplayName = "Заявка без емоджі, як у старіших версій, і з будь-якими іншими читається однаково (X40)")]
    public void ParseClaim_WhenEmojiVary()
    {
        const string plain = "🤖 Беру: суть\nЗона: src/Foo\nГілка: main";
        const string decorated = "🤖 🛠️ Беру: суть\n\n📁 Зона : src/Foo\n👩‍💻 Гілка: main";

        ClaimDetails? expected = _parser.ParseClaim(plain);
        ClaimDetails? actual = _parser.ParseClaim(decorated);

        Assert.NotNull(expected);
        Assert.Equivalent(expected, actual, strict: true);
    }

    [Theory(DisplayName = "Закриття — лише слово після позначки, без жодного іншого рядка")]
    [InlineData("🤖 Готово", ClaimClosingKind.Done)]
    [InlineData("  🤖готово.\r\n", ClaimClosingKind.Done)]
    [InlineData("🤖 Знято", ClaimClosingKind.Withdrawn)]
    [InlineData("🤖 ✅ Готово", ClaimClosingKind.Done)]
    [InlineData("🤖 Знято ↩️", ClaimClosingKind.Withdrawn)]
    [InlineData("🤖 Готово?", ClaimClosingKind.None)]
    [InlineData("Готово", ClaimClosingKind.None)]
    [InlineData("🤖 Готово на половину", ClaimClosingKind.None)]
    [InlineData("🤖 Не знято", ClaimClosingKind.None)]
    [InlineData("🤖", ClaimClosingKind.None)]
    [InlineData("\n🤖\n\nГотово\n", ClaimClosingKind.Done)]
    [InlineData("🤖 Готово\nале тести ще падають", ClaimClosingKind.None)]
    [InlineData("🤖 Знято.\n\nЛише частину зони", ClaimClosingKind.None)]
    public void ParseClosing_WhenTextVaries(string text, ClaimClosingKind expected)
    {
        ClaimClosingKind kind = _parser.ParseClosing(text);

        Assert.Equal(expected, kind);
    }
}
