using AgentCommunication.Domain.Messages;
using Xunit;

namespace AgentCommunication.Domain.Tests.Messages;

public sealed class MarkupParserTests
{
    private readonly MarkupParser _parser = new();

    [Theory(DisplayName = "Виділене стає жирним, зірочки зникають, межі вказують саме на нього")]
    [InlineData("**Можна.**\r\n\r\n- DTO вільні", "Можна.\n\n• DTO вільні", "Можна.")]
    [InlineData("🤖 **так**, а **ні** потім", "🤖 так, а ні потім", "так|ні")]
    [InlineData("(**API**)", "(API)", "API")]
    public void Parse_WhenTextIsMarked(string source, string expectedText, string expectedParts)
    {
        StyledText result = _parser.Parse(source);

        IEnumerable<string> parts = result.Spans.Select(x => result.Text.Substring(x.Offset, x.Length));
        string joinedParts = string.Join('|', parts);
        Assert.Equal(expectedText, result.Text);
        Assert.Equal(expectedParts, joinedParts);
        Assert.All(result.Spans, x => Assert.Equal(MessageStyle.Bold, x.Style));
    }

    [Theory(DisplayName = "Маски шляхів і непарні зірочки лишаються як були")]
    [InlineData("src/** і tests/**")]
    [InlineData("src/**/Foo і web/**/Bar")]
    [InlineData("**/a.cs і **/b.cs")]
    [InlineData("2 ** 3 ** 4")]
    [InlineData("**не закрито")]
    [InlineData("**два\nрядки**")]
    [InlineData("****")]
    [InlineData("5 - 3 і -x\n-y")]
    public void Parse_WhenStarsAreNotMarkup(string source)
    {
        StyledText result = _parser.Parse(source);

        Assert.Equal(source, result.Text);
        Assert.Empty(result.Spans);
    }
}
