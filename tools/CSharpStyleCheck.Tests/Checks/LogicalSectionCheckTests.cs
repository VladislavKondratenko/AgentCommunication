using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class LogicalSectionCheckTests
{
    [Fact(DisplayName = "Вісім інструкцій без жодного порожнього рядка — знахідка на назві методу")]
    public void Check_ReportsSolidBody()
    {
        string members = """
            void Run()
            {
                int a = 1;
                int b = 2;
                int c = 3;
                int d = 4;
                int e = 5;
                int f = 6;
                int g = 7;
                int h = 8;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal("S26:1", result);
    }

    [Fact(DisplayName = "Сім інструкцій без розривів — ще не порушення")]
    public void Check_AllowsSevenStatements()
    {
        string members = """
            void Run()
            {
                int a = 1;
                int b = 2;
                int c = 3;
                int d = 4;
                int e = 5;
                int f = 6;
                int g = 7;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Вісім інструкцій з одним розривом між ділянками — норма")]
    public void Check_AllowsEightStatementsWithOneGap()
    {
        string members = """
            void Run()
            {
                int a = 1;
                int b = 2;
                int c = 3;
                int d = 4;

                int e = 5;
                int f = 6;
                int g = 7;
                int h = 8;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Однорідні вирази-інструкції (реєстрації) — один блок, не порушення")]
    public void Check_AllowsHomogeneousExpressionStatements()
    {
        string members = """
            void Run()
            {
                Use(1);
                Use(2);
                Use(3);
                Use(4);
                Use(5);
                Use(6);
                Use(7);
                Use(8);
                Use(9);
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Порожній рядок після кожної з шести інструкцій — знахідка")]
    public void Check_ReportsScatteredBody()
    {
        string members = """
            void Run()
            {
                int a = 1;

                int b = 2;

                int c = 3;

                int d = 4;

                int e = 5;

                int f = 6;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal("S26:1", result);
    }

    [Fact(DisplayName = "П'ять інструкцій з розривами між усіма — ще не порушення")]
    public void Check_AllowsFiveScatteredStatements()
    {
        string members = """
            void Run()
            {
                int a = 1;

                int b = 2;

                int c = 3;

                int d = 4;

                int e = 5;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Чотири інструкції, де один розрив пропущено, — норма")]
    public void Check_AllowsMixedGaps()
    {
        string members = """
            void Run()
            {
                int a = 1;

                int b = 2;
                int c = 3;

                int d = 4;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Fact(DisplayName = "Рядок із коментарем не вважається порожнім")]
    public void Check_DoesNotTreatCommentAsGap()
    {
        string members = """
            void Run()
            {
                int a = 1;
                // чому саме так
                int b = 2;
                int c = 3;
                int d = 4;
                int e = 5;
                int f = 6;
                int g = 7;
                int h = 8;
            }
            """;

        string result = CheckRunner.Format(new LogicalSectionCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal("S26:1", result);
    }
}
