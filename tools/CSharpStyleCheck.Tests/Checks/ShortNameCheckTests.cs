using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class ShortNameCheckTests
{
    [Theory(DisplayName = "Локальні змінні й лямбди: однолітерні назви ловляться, винятки — ні")]
    [InlineData("int x = 1;", "C1:1")]
    [InlineData("int total = 1, y = 2;", "C1:1")]
    [InlineData("Func<int> f = () => 1;", "C1:1")]
    [InlineData("foreach (Order o in orders) { }", "C1:1")]
    [InlineData("Foo(out int n);", "C1:1")]
    [InlineData("if (value is Order o) { }", "C1:1")]
    [InlineData("try { } catch (Exception e) { }", "C1:1")]
    [InlineData("items.ForEach(x => { Use(x); });", "C1:1")]
    [InlineData("items.ForEach(delegate (int x) { Use(x); });", "C1:1")]
    [InlineData("for (int i = 0; i < 3; i++) { }", "")]
    [InlineData("foreach (int index in items) { }", "")]
    [InlineData("int _ = 0;", "")]
    [InlineData("Foo(out int _);", "")]
    [InlineData("items.Where(x => x.IsActive);", "")]
    [InlineData("items.Select((a, b) => a + b);", "")]
    [InlineData("Func<int, int> selector = _ => 1;", "")]
    public void Check_ReportsSingleLetterLocals(string body, string expected)
    {
        string result = CheckRunner.Format(new ShortNameCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(expected, result);
    }

    [Fact(DisplayName = "Параметр багаторядкової лямбди-виразу — знахідка")]
    public void Check_ReportsParameterOfMultiLineLambda()
    {
        string body = """
            items.Select(x =>
                x.Id);
            """;

        string result = CheckRunner.Format(new ShortNameCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal("C1:1", result);
    }

    [Theory(DisplayName = "Поля й параметри методів: однолітерні назви ловляться")]
    [InlineData("private int f;", "C1:1")]
    [InlineData("void Run(int n) { }", "C1:1")]
    [InlineData("Sample(int n) { }", "C1:1")]
    [InlineData("void Run(int a, int b) { }", "C1:1,C1:1")]
    [InlineData("void Run(int count, string name) { }", "")]
    [InlineData("void Run(int _) { }", "")]
    [InlineData("private const int Max = 3;", "")]
    [InlineData("private int _count;", "")]
    public void Check_ReportsSingleLetterMembers(string members, string expected)
    {
        string result = CheckRunner.Format(new ShortNameCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(expected, result);
    }
}
