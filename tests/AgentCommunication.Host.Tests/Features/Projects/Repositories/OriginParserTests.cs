using AgentCommunication.Host.Features.Projects.Repositories;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Repositories;

public sealed class OriginParserTests
{
    private const string ExpectedName = "acme/budget.web";

    private readonly OriginParser _parser = new();

    [Theory(DisplayName = "Назва однакова для всіх видів адреси origin")]
    [InlineData("https://github.com/acme/budget.web.git")]
    [InlineData("https://github.com/acme/budget.web")]
    [InlineData("https://github.com/acme/budget.web/")]
    [InlineData("https://person:token@github.com/acme/budget.web.git")]
    [InlineData("https://www.github.com/acme/budget.web.git")]
    [InlineData("https://GitHub.com:443/acme/budget.web")]
    [InlineData("git@github.com:acme/budget.web.git")]
    [InlineData("git@github-work:acme/budget.web")]
    [InlineData("ssh://git@github.com/acme/budget.web.git")]
    [InlineData("ssh://git@ssh.github.com:443/acme/budget.web.git")]
    public void FindRepositoryName_WhenAddressIsSupported(string address)
    {
        string config = $"[core]\r\n\tbare = false\r\n[remote \"origin\"]\r\n\turl = {address}\r\n\tfetch = +refs\r\n";

        string? name = _parser.FindRepositoryName(config);

        Assert.Equal(ExpectedName, name);
    }

    [Theory(DisplayName = "Адреса іншого виду не дає назви")]
    [InlineData("C:/repos/budget")]
    [InlineData("/srv/acme/budget")]
    [InlineData("../acme/budget")]
    [InlineData("file:///acme/budget")]
    [InlineData("https://gitlab.com/group/acme/budget.git")]
    [InlineData("https://github.com/budget")]
    [InlineData("https://gitlab.com/acme/budget.git")]
    [InlineData("https://github.com.example.org/acme/budget.git")]
    [InlineData("https://github.com@example.org/acme/budget.git")]
    [InlineData("https://github.com:token@example.org/acme/budget.git")]
    public void FindRepositoryName_WhenAddressIsUnsupported(string address)
    {
        string config = $"[remote \"origin\"]\n\turl = {address}\n";

        string? name = _parser.FindRepositoryName(config);

        Assert.Null(name);
    }

    [Fact(DisplayName = "Береться саме origin, а не інший remote чи закоментований рядок")]
    public void FindRepositoryName_WhenSeveralRemotes()
    {
        const string config = """
            [remote "upstream"]
                url = https://github.com/other/first.git
            [Remote "origin"]
                # url = https://github.com/other/commented.git
                pushurl = https://github.com/other/push.git
                URL = "https://github.com/acme/budget.web.git" ; comment
            [branch "main"]
                url = https://github.com/other/last.git
            """;

        string? name = _parser.FindRepositoryName(config);

        Assert.Equal(ExpectedName, name);
    }

    [Fact(DisplayName = "Без origin назви немає")]
    public void FindRepositoryName_WhenOriginIsMissing()
    {
        const string config = """
            [remote "upstream"]
                url = https://github.com/acme/budget.web.git
            """;

        string? name = _parser.FindRepositoryName(config);

        Assert.Null(name);
    }
}
