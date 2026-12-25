using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Guidance;

public sealed class ProgramCallBuilderTests
{
    private readonly IProcessEnvironment _environment = Substitute.For<IProcessEnvironment>();

    [Theory(DisplayName = "Шлях у лапках: пробіл, апостроф і $ не ламають команду оболонки")]
    [InlineData("/opt/agent tools/cli", "'/opt/agent tools/cli'")]
    [InlineData("/home/o'brien/cli", @"'/home/o'\''brien/cli'")]
    [InlineData("/opt/$HOME/cli", "'/opt/$HOME/cli'")]
    [InlineData(null, "agentcomm")]
    public void BuildCall_WhenPathVaries(string? path, string expected)
    {
        _environment.ProgramPath.Returns(path);
        ProgramCallBuilder builder = new(_environment);

        string call = builder.BuildCall();

        Assert.Equal(expected, call);
    }

    [Fact(DisplayName = "Розділювач системи стає прямою рискою")]
    public void BuildCall_WhenPathUsesSystemSeparator()
    {
        string path = Path.Combine("tools", "cli");
        _environment.ProgramPath.Returns(path);
        ProgramCallBuilder builder = new(_environment);

        string call = builder.BuildCall();

        Assert.Equal("'tools/cli'", call);
    }
}
