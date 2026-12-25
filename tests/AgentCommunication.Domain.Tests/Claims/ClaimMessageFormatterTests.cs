using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class ClaimMessageFormatterTests
{
    private readonly ClaimMessageFormatter _formatter = new();
    private readonly ClaimMessageParser _parser = new();

    [Fact(DisplayName = "Заявка з усіма полями складається за форматом X7 без позначки агента")]
    public void FormatClaim_WhenAllFieldsAreSet()
    {
        ClaimDetails details = BuildFullDetails();
        string expected = string.Join(
            '\n',
            "Беру: вихід учасника із сім'ї",
            "Контекст: зараз людину прибирає лише власник",
            "Зона: src/Services/Families, web/src/pages/Family",
            "Гілка: feature/leave-family",
            "Контракти: БД Families, API",
            "Рішення: X63, X64",
            "ROADMAP: 1.3");

        string text = _formatter.FormatClaim(details).Text;

        Assert.Equal(expected, text);
    }

    [Theory(DisplayName = "Жирний — рядок «Беру», цитата — усе від зони; контекст лишається звичайним текстом")]
    [InlineData("")]
    [InlineData("навіщо це")]
    public void FormatClaim_WhenStyled(string context)
    {
        ClaimDetails details = ClaimFactory.BuildDetails("src/Foo") with { Context = context };

        StyledText claim = _formatter.FormatClaim(details);

        string bold = ReadPart(claim, MessageStyle.Bold);
        string quote = ReadPart(claim, MessageStyle.Quote);
        Assert.Equal($"Беру: {details.Summary}", bold);
        Assert.StartsWith("Зона: src/Foo\nГілка: ", quote, StringComparison.Ordinal);
        Assert.EndsWith(quote, claim.Text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Контекст має межу довжини: текст запиту цілком у групу не піде")]
    [InlineData(400, true)]
    [InlineData(401, false)]
    public void FormatClaim_WhenContextIsLong(int length, bool isAccepted)
    {
        string context = new('а', length);
        ClaimDetails details = ClaimFactory.BuildDetails("src/Foo") with { Context = context };

        Exception? failure = Record.Exception(() => _formatter.FormatClaim(details));

        bool isSent = failure is null;
        Assert.Equal(isAccepted, isSent);
    }

    [Fact(DisplayName = "Складена заявка після позначки агента розбирається в той самий зміст")]
    public void FormatClaim_WhenParsedBack()
    {
        ClaimDetails details = BuildFullDetails();

        string text = _formatter.FormatClaim(details).Text;
        ClaimDetails? parsed = _parser.ParseClaim($"{AgentMark.Value} {text}");

        Assert.Equivalent(details, parsed, strict: true);
    }

    [Theory(DisplayName = "Перенос рядка в суті не створює підробленого поля")]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    [InlineData("\u2028")]
    [InlineData("\u0085")]
    [InlineData("\v")]
    public void FormatClaim_WhenSummaryHasLineBreak(string lineBreak)
    {
        ClaimDetails details = ClaimFactory.BuildDetails("src/Foo") with
        {
            Summary = $"суть{lineBreak}Контракти: API",
            Branch = $"main{lineBreak}Рішення: X1",
        };

        string text = _formatter.FormatClaim(details).Text;
        ClaimDetails? parsed = _parser.ParseClaim($"{AgentMark.Value} {text}");

        Assert.NotNull(parsed);
        Assert.Equal("суть Контракти: API", parsed.Summary);
        Assert.Equal("main Рішення: X1", parsed.Branch);
        Assert.Empty(parsed.Contracts);
        Assert.Empty(parsed.Decisions);
    }

    [Theory(DisplayName = "Порожня суть чи гілка — відмова")]
    [InlineData("", "main")]
    [InlineData(" \n ", "main")]
    [InlineData("суть", " ")]
    public void FormatClaim_WhenRequiredTextIsEmpty(string summary, string branch)
    {
        ClaimDetails details = ClaimFactory.BuildDetails("src/Foo") with { Summary = summary, Branch = branch };

        DomainException exception = Assert.Throws<DomainException>(() => _formatter.FormatClaim(details));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Theory(DisplayName = "Порожня зона, шлях поза корінь, з диском, комою чи маскою — відмова")]
    [InlineData]
    [InlineData(" ")]
    [InlineData("src/Foo", "../Other")]
    [InlineData("C:\\Repo\\src")]
    [InlineData("src/a,b")]
    [InlineData("src/*.cs")]
    [InlineData("src/**/Foo")]
    [InlineData("src/Fo?")]
    [InlineData("**")]
    public void FormatClaim_WhenZoneIsInvalid(params string[] zone)
    {
        ClaimDetails details = ClaimFactory.BuildDetails(zone);

        DomainException exception = Assert.Throws<DomainException>(() => _formatter.FormatClaim(details));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Theory(DisplayName = "Кінцева маска теки в зоні прибирається")]
    [InlineData("src/Foo/**")]
    [InlineData("src/Foo/*")]
    public void FormatClaim_WhenZoneEndsWithMask(string path)
    {
        ClaimDetails details = ClaimFactory.BuildDetails(path);

        string text = _formatter.FormatClaim(details).Text;
        string[] lines = text.Split('\n');

        Assert.Contains("Зона: src/Foo", lines);
    }

    [Theory(DisplayName = "Закриття складається одним словом")]
    [InlineData(ClaimClosingKind.Done, "Готово")]
    [InlineData(ClaimClosingKind.Withdrawn, "Знято")]
    public void FormatClosing_WhenKindIsKnown(ClaimClosingKind kind, string expected)
    {
        string text = _formatter.FormatClosing(kind).Text;
        ClaimClosingKind parsed = _parser.ParseClosing($"{AgentMark.Value} {text}");

        Assert.Equal(expected, text);
        Assert.Equal(kind, parsed);
    }

    [Fact(DisplayName = "Невідомий вид закриття — відмова")]
    public void FormatClosing_WhenKindIsNone()
    {
        DomainException exception = Assert.Throws<DomainException>(
            () => _formatter.FormatClosing(ClaimClosingKind.None));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    private static string ReadPart(StyledText text, MessageStyle style)
    {
        MessageSpan span = Assert.Single(text.Spans, x => x.Style == style);

        return text.Text.Substring(span.Offset, span.Length);
    }

    private static ClaimDetails BuildFullDetails()
    {
        return new()
        {
            Summary = "вихід учасника із сім'ї",
            Context = "зараз людину прибирає лише власник",
            Zone = ["src/Services/Families", "web/src/pages/Family"],
            Branch = "feature/leave-family",
            Contracts = ["БД Families", "API"],
            Decisions = ["X63", "X64"],
            RoadmapItems = ["1.3"],
        };
    }
}
