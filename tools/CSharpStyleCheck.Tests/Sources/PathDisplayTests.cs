using Xunit;
using CSharpStyleCheck.Sources;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Sources;

public sealed class PathDisplayTests
{
    [Fact(DisplayName = "Шлях усередині поточного каталогу — відносний, з `/`")]
    public void Format_ReturnsRelativePath_InsideBase()
    {
        using TempWorkspace workspace = new();
        string file = Path.Combine(workspace.Root, "src", "Deep", "File.cs");

        string result = PathDisplay.Format(file, workspace.Root);

        Assert.Equal("src/Deep/File.cs", result);
    }

    [Fact(DisplayName = "Шлях поза поточним каталогом — абсолютний, з `/`")]
    public void Format_ReturnsAbsolutePath_OutsideBase()
    {
        using TempWorkspace workspace = new();
        string file = Path.Combine(workspace.Root, "File.cs");
        string baseDirectory = Path.Combine(workspace.Root, "src");

        string result = PathDisplay.Format(file, baseDirectory);

        Assert.Equal(file.Replace('\\', '/'), result);
    }
}
