using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class MethodLengthCheckTests
{
    private const string Statement = "    Use();\n";

    [Theory(DisplayName = "Метод довший за 30 рядків (сигнатура, дужки й тіло) — знахідка")]
    [InlineData("void Run()", 27, "")]
    [InlineData("void Run()", 28, "S11:1")]
    [InlineData("Sample()", 27, "")]
    [InlineData("Sample()", 28, "S11:1")]
    public void Check_ReportsMethodsOverThirtyLines(string signature, int bodyLines, string expected)
    {
        string members = BuildMember(signature, bodyLines);

        string result = CheckRunner.Format(new MethodLengthCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(expected, result);
    }

    [Fact(DisplayName = "Атрибути над сигнатурою у довжину не входять, знахідка — на рядку сигнатури")]
    public void Check_DoesNotCountAttributes()
    {
        string members = $"[Obsolete]\n{BuildMember("void Run()", 27)}";

        string result = CheckRunner.Format(new MethodLengthCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Довгий метод з атрибутом: знахідка на рядку сигнатури")]
    public void Check_ReportsLineOfSignatureAfterAttribute()
    {
        string members = $"[Obsolete]\n{BuildMember("void Run()", 28)}";

        string result = CheckRunner.Format(new MethodLengthCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal("S11:2", result);
    }

    [Fact(DisplayName = "Довга локальна функція рахується окремо, зовнішній метод теж довгий")]
    public void Check_ReportsLongLocalFunction()
    {
        string members = $"void Run()\n{{\n{BuildMember("void Inner()", 28)}\n}}";

        string result = CheckRunner.Format(new MethodLengthCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal("S11:1,S11:3", result);
    }

    private static string BuildMember(string signature, int bodyLines)
    {
        IEnumerable<string> statements = Enumerable.Repeat(Statement, bodyLines);
        string body = string.Join(string.Empty, statements);
        return $"{signature}\n{{\n{body}}}";
    }
}
