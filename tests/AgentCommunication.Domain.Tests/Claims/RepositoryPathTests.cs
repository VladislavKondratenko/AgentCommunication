using AgentCommunication.Domain.Claims;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class RepositoryPathTests
{
    [Theory(DisplayName = "Шлях зводиться до одного вигляду, а шлях поза корінь відкидається")]
    [InlineData("src\\Foo\\", "src/Foo")]
    [InlineData("src/Foo/**", "src/Foo")]
    [InlineData("src\\Foo\\*", "src/Foo")]
    [InlineData("src/Foo/**/*/", "src/Foo")]
    [InlineData("src/**/Foo", "src/**/Foo")]
    [InlineData("./**", ".")]
    [InlineData("/src//Foo", "src/Foo")]
    [InlineData("./src/./Foo", "src/Foo")]
    [InlineData("src/Old/../Foo", "src/Foo")]
    [InlineData("src/..", ".")]
    [InlineData("/", ".")]
    [InlineData("", null)]
    [InlineData("..", null)]
    [InlineData("src/../../Foo", null)]
    [InlineData("D:\\Repo", null)]
    public void Normalize_WhenPathVaries(string path, string? expected)
    {
        string? normalized = RepositoryPath.Normalize(path);

        Assert.Equal(expected, normalized);
    }
}
