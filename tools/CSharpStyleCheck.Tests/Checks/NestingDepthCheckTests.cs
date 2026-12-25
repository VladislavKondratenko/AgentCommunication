using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class NestingDepthCheckTests
{
    [Theory(DisplayName = "Третій рівень вкладених блоків керування — знахідка на рядку цього блоку")]
    [InlineData("if (a) { foreach (int item in items) { Use(item); } }", "")]
    [InlineData("if (a) { if (b) { if (c) { Use(); } } }", "S12:1")]
    [InlineData("if (a) { if (b) { if (c) { if (d) { Use(); } } } }", "S12:1")]
    [InlineData("try { if (a) { while (b) { Use(); } } } catch { }", "S12:1")]
    [InlineData("try { Use(); } catch { if (a) { foreach (int item in items) { Use(); } } }", "S12:1")]
    [InlineData("using (Stream stream = Open()) { if (a) { if (b) { Use(); } } }", "S12:1")]
    [InlineData("using Stream stream = Open(); if (a) { if (b) { Use(); } }", "")]
    [InlineData("if (a) { if (b) { int value = state switch { 1 => 2, _ => 3 }; } }", "")]
    public void Check_ReportsDepthOverTwo(string body, string expected)
    {
        string result = CheckRunner.Format(new NestingDepthCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(expected, result);
    }

    [Fact(DisplayName = "Знахідка — на третьому блоці, а не на початку методу")]
    public void Check_ReportsLineOfDeepStatement()
    {
        string body = """
            if (a)
            {
                foreach (int item in items)
                {
                    while (b)
                    {
                        Use(item);
                    }
                }
            }
            """;

        string result = CheckRunner.Format(new NestingDepthCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal("S12:5", result);
    }

    [Fact(DisplayName = "Ланцюжок else if не збільшує вкладеність")]
    public void Check_DoesNotDeepenElseIfChain()
    {
        string body = """
            if (a)
            {
                Use(1);
            }
            else if (b)
            {
                foreach (int item in items)
                {
                    Use(item);
                }
            }
            else
            {
                Use(3);
            }
            """;

        string result = CheckRunner.Format(new NestingDepthCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Тіло лямбди рахується окремою одиницею з нуля")]
    public void Check_CountsLambdaBodyIndependently()
    {
        string body = """
            if (a)
            {
                foreach (int item in items)
                {
                    items.ForEach(value =>
                    {
                        if (b)
                        {
                            Use(value);
                        }
                    });
                }
            }
            """;

        string result = CheckRunner.Format(new NestingDepthCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Локальна функція рахується окремою одиницею з нуля")]
    public void Check_CountsLocalFunctionIndependently()
    {
        string body = """
            if (a)
            {
                foreach (int item in items)
                {
                    void Inner()
                    {
                        if (b)
                        {
                            Use();
                        }
                    }
                }
            }
            """;

        string result = CheckRunner.Format(new NestingDepthCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(string.Empty, result);
    }
}
