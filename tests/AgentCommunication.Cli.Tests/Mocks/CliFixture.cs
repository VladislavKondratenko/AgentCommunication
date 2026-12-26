using System.Globalization;
using AgentCommunication.Cli.Features.Hooks;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Updates;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Уся утиліта з дублером фонового процесу: ні каналу, ні Telegram (T5).</summary>
internal sealed class CliFixture
{
    public const string SessionId = "session-1";
    public const string ProgramPath = "/opt/agent tools/AgentCommunication.Cli";
    public const string ProgramCall = "'/opt/agent tools/AgentCommunication.Cli'";
    public const string Folder = "/work/family-app";
    public const string Ukrainian = "uk";
    public const string English = "en";

    private readonly IProcessEnvironment _environment = Substitute.For<IProcessEnvironment>();
    private readonly IStandardInput _standardInput = Substitute.For<IStandardInput>();
    private readonly ILanguagePreference _languagePreference = Substitute.For<ILanguagePreference>();
    private readonly ServiceCollection _services = new();

    public CliFixture()
    {
        _environment.CurrentFolder.Returns(Folder);
        _environment.ProgramPath.Returns(ProgramPath);
        _environment.FindVariable(AgentSessionProvider.SessionVariable).Returns(SessionId);
        SetLanguage(Ukrainian);
        SetOwnClaims();
        SetActiveClaims();
        SetNewMessages();
        VersionNews.FindNewVersion().Returns((string?)null);

        _services.AddCli();
        _services.AddSingleton(Host);
        _services.AddSingleton(_environment);
        _services.AddSingleton(_standardInput);
        _services.AddSingleton(_languagePreference);
        _services.AddSingleton(VersionNews);
    }

    public IAgentHost Host { get; } = Substitute.For<IAgentHost>();
    public IVersionNews VersionNews { get; } = Substitute.For<IVersionNews>();

    public static AgentSession Session { get; } = new() { SessionId = SessionId, Folder = Folder };

    public void SetLanguage(string cultureName)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
        _languagePreference.Culture.Returns(culture);
    }

    public void SetCurrentFolder(string folder)
    {
        _environment.CurrentFolder.Returns(folder);
    }

    public void SetProgramPath(string path)
    {
        _environment.ProgramPath.Returns(path);
    }

    public void SetNewMessages(params IReadOnlyList<InboxMessage> messages)
    {
        Host.ReadNewMessagesAsync(Session, Arg.Any<CancellationToken>()).Returns(messages);
    }

    public void SetOwnClaims(params IReadOnlyList<Claim> claims)
    {
        Host.GetOwnClaimsAsync(Session, Arg.Any<CancellationToken>()).Returns(claims);
    }

    public void SetActiveClaims(params IReadOnlyList<Claim> claims)
    {
        Host.GetActiveClaimsAsync(Session, Arg.Any<CancellationToken>()).Returns(claims);
    }

    public void RemoveSessionVariable()
    {
        _environment.FindVariable(AgentSessionProvider.SessionVariable).Returns((string?)null);
    }

    public void SetLinkVariables(string? address, string? token)
    {
        _environment.FindVariable(SessionLink.AddressVariable).Returns(address);
        _environment.FindVariable(SessionLink.TokenVariable).Returns(token);
    }

    public void SetExpiredTimeLimits()
    {
        SetTimeProvider(new ExpiredTimeProvider());
    }

    public void SetTimeProvider(TimeProvider timeProvider)
    {
        _services.AddSingleton(timeProvider);
    }

    public void SetHostConfigurationError(Exception exception)
    {
        _services.AddSingleton<IAgentHost>(_ => throw exception);
    }

    public async ValueTask<CommandResult> RunAsync(params string[] arguments)
    {
        await using ServiceProvider provider = _services.BuildServiceProvider();
        ICliApplication application = provider.GetRequiredService<ICliApplication>();

        return await application.RunAsync(arguments, CancellationToken.None);
    }

    public async ValueTask<CommandResult> RunHookAsync(string hookName, string inputJson)
    {
        _standardInput.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(inputJson);

        return await RunAsync("hook", hookName);
    }
}
