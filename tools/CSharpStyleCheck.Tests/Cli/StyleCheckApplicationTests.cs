using Xunit;
using CSharpStyleCheck.Cli;
using CSharpStyleCheck.Sources;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Cli;

public sealed class StyleCheckApplicationTests
{
    private const string CleanSource = "class Sample\n{\n    void Run()\n    {\n        int count = 1;\n    }\n}\n";
    private const string VarSource = "class Sample\n{\n    void Run()\n    {\n        var count = 1;\n    }\n}\n";
    private const string TwoVarsAndBadNameSource = "class Sample\n{\n    void Orders()\n    {\n        var first = 1;\n        var second = 2;\n    }\n}\n";

    [Fact(DisplayName = "Без знахідок: код виходу 0 і рядок «Разом: 0»")]
    public void Run_ReturnsZero_WhenNoFindings()
    {
        using TempWorkspace workspace = new();
        string file = workspace.WriteFile("Clean.cs", CleanSource);

        (int exitCode, string output, _) = Execute(file);

        Assert.Equal(0, exitCode);
        Assert.Equal($"Разом: 0{Environment.NewLine}", output);
    }

    [Fact(DisplayName = "Є знахідки: код виходу 1, рядок `шлях:рядок: [ПРАВИЛО] повідомлення` і «Разом»")]
    public void Run_ReturnsOne_AndFormatsFindings()
    {
        using TempWorkspace workspace = new();
        string file = workspace.WriteFile("Dirty.cs", VarSource);
        string displayPath = PathDisplay.Format(file, Directory.GetCurrentDirectory());

        (int exitCode, string output, _) = Execute(file);

        string[] lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(1, exitCode);
        Assert.StartsWith($"{displayPath}:5: [S16] ", lines[0]);
        Assert.Equal("Разом: 1", lines[1]);
    }

    [Fact(DisplayName = "--summary: кількість за правилами в порядку правил і рядок «Разом»")]
    public void Run_PrintsRuleCounts_WithSummaryFlag()
    {
        using TempWorkspace workspace = new();
        string file = workspace.WriteFile("Dirty.cs", TwoVarsAndBadNameSource);

        (int exitCode, string output, _) = Execute(file, "--summary");

        string[] lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(1, exitCode);
        string[] expected = ["C1 1", "S16 2", "Разом: 3"];
        Assert.Equal(expected, lines);
    }

    [Fact(DisplayName = "Знахідки відсортовані за шляхом і рядком")]
    public void Run_SortsFindingsByPathAndLine()
    {
        using TempWorkspace workspace = new();
        workspace.WriteFile("B.cs", VarSource);
        workspace.WriteFile("A.cs", TwoVarsAndBadNameSource);

        (_, string output, _) = Execute(workspace.Root);

        string[] lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("A.cs:3: [C1]", lines[0]);
        Assert.Contains("A.cs:5: [S16]", lines[1]);
        Assert.Contains("A.cs:6: [S16]", lines[2]);
        Assert.Contains("B.cs:5: [S16]", lines[3]);
    }

    [Fact(DisplayName = "Теки обходяться рекурсивно, `bin`, `obj` і `Migrations` пропускаються")]
    public void Run_SkipsBuildAndMigrationDirectories()
    {
        using TempWorkspace workspace = new();
        workspace.WriteFile("bin/Debug/InBin.cs", VarSource);
        workspace.WriteFile("src/obj/InObj.cs", VarSource);
        workspace.WriteFile("src/Data/Migrations/InMigrations.cs", VarSource);
        workspace.WriteFile("src/Deep/Nested/Included.cs", VarSource);

        (_, string output, _) = Execute(workspace.Root);

        string[] lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Contains("Included.cs:5: [S16]", lines[0]);
    }

    [Theory(DisplayName = "Помилка аргументів: код виходу 2 і повідомлення в stderr")]
    [InlineData("")]
    [InlineData("--bogus")]
    [InlineData("--summary")]
    public void Run_ReturnsTwo_OnArgumentErrors(string argument)
    {
        string[] arguments = argument.Length == 0 ? [] : [argument];

        (int exitCode, string output, string error) = Execute(arguments);

        Assert.Equal(2, exitCode);
        Assert.Equal(string.Empty, output);
        Assert.StartsWith("Помилка:", error);
    }

    [Fact(DisplayName = "Шлях, якого немає, — код виходу 2")]
    public void Run_ReturnsTwo_WhenPathMissing()
    {
        using TempWorkspace workspace = new();
        string missing = Path.Combine(workspace.Root, "Missing.cs");

        (int exitCode, _, string error) = Execute(missing);

        Assert.Equal(2, exitCode);
        Assert.Contains("шлях не існує", error);
    }

    private static (int ExitCode, string Output, string Error) Execute(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = StyleCheckApplication.Run(arguments, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }
}
