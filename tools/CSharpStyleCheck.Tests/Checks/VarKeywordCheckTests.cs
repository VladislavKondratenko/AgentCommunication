using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class VarKeywordCheckTests
{
    [Theory(DisplayName = "`var` у будь-якій позиції — знахідка, явні типи й слово в рядку — ні")]
    [InlineData("var count = 1;", "S16:1")]
    [InlineData("foreach (var item in items) { }", "S16:1")]
    [InlineData("for (var index = 0; index < 1; index++) { }", "S16:1")]
    [InlineData("using var stream = Open();", "S16:1")]
    [InlineData("Foo(out var value);", "S16:1")]
    [InlineData("if (item is var captured) { }", "S16:1")]
    [InlineData("var (first, second) = pair;", "S16:1")]
    [InlineData("int count = 1; List<int> items = new();", "")]
    [InlineData("""string text = "var";""", "")]
    [InlineData("int varCount = 1; // var у коментарі", "")]
    public void Check_ReportsVarKeyword(string body, string expected)
    {
        string result = CheckRunner.Format(new VarKeywordCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(expected, result);
    }

    [Fact(DisplayName = "Кожне `var` дає знахідку на своєму рядку")]
    public void Check_ReportsEveryLine()
    {
        string body = """
            var first = 1;
            int second = 2;
            var third = 3;
            """;

        string result = CheckRunner.Format(new VarKeywordCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal("S16:1,S16:3", result);
    }
}
