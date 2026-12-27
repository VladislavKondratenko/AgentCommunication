using System.IO.Pipes;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Tests.Mocks;
using AgentCommunication.Protocol.Window;
using AutoFixture.Xunit2;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Client;

public sealed class ProtocolClientTests
{
    private const int Once = 1;

    [Theory(DisplayName = "Подача заявки: запит і результат проходять канал без втрат"), AutoData]
    public async Task SubmitClaimAsync_WhenServerRuns(SubmitClaimRequest request, SubmitClaimResult expected)
    {
        await using TestChannel channel = new();
        SubmitClaimRequest? received = null;
        channel.AgentHost
            .SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                received = call.Arg<SubmitClaimRequest>();
                return expected;
            });
        channel.StartServer();

        SubmitClaimResult result = await channel.AgentClient.SubmitClaimAsync(request, channel.Token);

        Assert.Equivalent(expected, result, strict: true);
        Assert.Equivalent(request, received, strict: true);
        channel.Launcher.DidNotReceive().Launch();
    }

    [Theory(DisplayName = "Закриття заявки, відповідь і роль оркестратора доходять до своїх реалізацій"), AutoData]
    public async Task AgentActions_WhenServerRuns(
        CloseClaimRequest closing, ReplyRequest reply, OrchestratorRequest orchestrator)
    {
        await using TestChannel channel = new();
        channel.StartServer();

        await channel.AgentClient.CloseClaimAsync(closing, channel.Token);
        await channel.AgentClient.SendReplyAsync(reply, channel.Token);
        await channel.AgentClient.SetOrchestratorAsync(orchestrator, channel.Token);

        await channel.AgentHost.Received(Once).CloseClaimAsync(closing, Arg.Any<CancellationToken>());
        await channel.AgentHost.Received(Once).SendReplyAsync(reply, Arg.Any<CancellationToken>());
        await channel.AgentHost.Received(Once).SetOrchestratorAsync(orchestrator, Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Зображення: шлях повертається, надсилання доходить без втрат"), AutoData]
    public async Task ImageExchange_WhenServerRuns(AttachmentRequest download, SendImageRequest upload, string expectedPath)
    {
        await using TestChannel channel = new();
        channel.AgentHost.DownloadImageAsync(download, Arg.Any<CancellationToken>()).Returns(expectedPath);
        channel.StartServer();

        string path = await channel.AgentClient.DownloadImageAsync(download, channel.Token);
        await channel.AgentClient.SendImageAsync(upload, channel.Token);

        Assert.Equal(expectedPath, path);
        await channel.AgentHost.Received(Once).SendImageAsync(upload, Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Файл і зображення того самого повідомлення — різні запити"), AutoData]
    public async Task Downloads_WhenServerRuns(AttachmentRequest request, string imagePath, DownloadedFile expectedFile)
    {
        await using TestChannel channel = new();
        channel.AgentHost.DownloadImageAsync(request, Arg.Any<CancellationToken>()).Returns(imagePath);
        channel.AgentHost.DownloadFileAsync(request, Arg.Any<CancellationToken>()).Returns(expectedFile);
        channel.StartServer();

        string image = await channel.AgentClient.DownloadImageAsync(request, channel.Token);
        DownloadedFile file = await channel.AgentClient.DownloadFileAsync(request, channel.Token);

        Assert.Equal(imagePath, image);
        Assert.Equal(expectedFile, file);
    }

    [Theory(DisplayName = "Активні й власні заявки повертаються без втрат і не плутаються між собою"), AutoData]
    public async Task ClaimQueries_WhenServerRuns(AgentSession session, Claim active, Claim own)
    {
        await using TestChannel channel = new();
        channel.AgentHost.GetActiveClaimsAsync(session, Arg.Any<CancellationToken>()).Returns([active]);
        channel.AgentHost.GetOwnClaimsAsync(session, Arg.Any<CancellationToken>()).Returns([own]);
        channel.StartServer();

        IReadOnlyList<Claim> activeClaims = await channel.AgentClient.GetActiveClaimsAsync(session, channel.Token);
        IReadOnlyList<Claim> ownClaims = await channel.AgentClient.GetOwnClaimsAsync(session, channel.Token);

        Claim actualActive = Assert.Single(activeClaims);
        Claim actualOwn = Assert.Single(ownClaims);
        Assert.Equivalent(active, actualActive, strict: true);
        Assert.Equivalent(own, actualOwn, strict: true);
    }

    [Theory(DisplayName = "Непрочитані повідомлення повертаються від своєї реалізації"), AutoData]
    public async Task ReadNewMessagesAsync_WhenServerRuns(AgentSession session, InboxMessage unread)
    {
        await using TestChannel channel = new();
        channel.AgentHost.ReadNewMessagesAsync(session, Arg.Any<CancellationToken>()).Returns([unread]);
        channel.StartServer();

        IReadOnlyList<InboxMessage> unreadList = await channel.AgentClient.ReadNewMessagesAsync(session, channel.Token);

        InboxMessage actual = Assert.Single(unreadList);
        Assert.Equivalent(unread, actual, strict: true);
    }

    [Theory(DisplayName = "Стан з'єднання й репозиторій повертаються від своїх реалізацій"), AutoData]
    public async Task WindowQueries_WhenServerRuns(ConnectionStatus status, RepositoryInfo repository)
    {
        await using TestChannel channel = new();
        channel.WindowHost.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(status);
        channel.WindowHost.GetRepositoryAsync(repository.Folder, Arg.Any<CancellationToken>()).Returns(repository);
        channel.StartServer();

        ConnectionStatus actualStatus = await channel.WindowClient.GetConnectionAsync(channel.Token);
        RepositoryInfo actualRepository = await channel.WindowClient.GetRepositoryAsync(repository.Folder, channel.Token);

        Assert.Equal(status, actualStatus);
        Assert.Equal(repository, actualRepository);
    }

    [Theory(DisplayName = "Списки груп і проєктів повертаються від своїх реалізацій"), AutoData]
    public async Task WindowLists_WhenServerRuns(GroupSummary group, ProjectSummary project)
    {
        await using TestChannel channel = new();
        channel.WindowHost.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns([group]);
        channel.WindowHost.GetProjectsAsync(Arg.Any<CancellationToken>()).Returns([project]);
        channel.StartServer();

        IReadOnlyList<GroupSummary> groups = await channel.WindowClient.GetGroupsAsync(channel.Token);
        IReadOnlyList<ProjectSummary> projects = await channel.WindowClient.GetProjectsAsync(channel.Token);

        Assert.Equal([group], groups);
        Assert.Equal([project], projects);
    }

    [Theory(DisplayName = "Перетворення групи: id доходить, супергрупа повертається без втрат"), AutoData]
    public async Task ConvertGroupAsync_WhenServerRuns(long groupId, GroupSummary supergroup)
    {
        await using TestChannel channel = new();
        channel.WindowHost.ConvertGroupAsync(groupId, Arg.Any<CancellationToken>()).Returns(supergroup);
        channel.StartServer();

        GroupSummary actual = await channel.WindowClient.ConvertGroupAsync(groupId, channel.Token);

        Assert.Equal(supergroup, actual);
        await channel.WindowHost.Received(Once).ConvertGroupAsync(groupId, Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Дії входу доходять до своїх реалізацій"), AutoData]
    public async Task LoginActions_WhenServerRuns(ApiKey key, LoginAnswer answer)
    {
        await using TestChannel channel = new();
        channel.StartServer();

        await channel.WindowClient.StartLoginAsync(key, channel.Token);
        await channel.WindowClient.ResetLoginAsync(channel.Token);
        await channel.WindowClient.SubmitLoginAnswerAsync(answer, channel.Token);
        await channel.WindowClient.CloseSessionAsync(channel.Token);

        await channel.WindowHost.Received(Once).StartLoginAsync(key, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).ResetLoginAsync(Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).SubmitLoginAnswerAsync(answer, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).CloseSessionAsync(Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Дії з проєктами доходять до своїх реалізацій"), AutoData]
    public async Task ProjectActions_WhenServerRuns(NewProject project, ProjectChange change)
    {
        const string ExtraRepository = "owner/extra";
        const string RemovedRepository = "owner/removed";
        const bool IsPaused = true;
        await using TestChannel channel = new();
        channel.StartServer();

        await channel.WindowClient.AddProjectAsync(project, channel.Token);
        await channel.WindowClient.UpdateProjectAsync(change, channel.Token);
        await channel.WindowClient.AddExtraForTodayAsync(ExtraRepository, channel.Token);
        await channel.WindowClient.RemoveProjectAsync(RemovedRepository, channel.Token);
        await channel.WindowClient.UpdatePauseForAllAsync(IsPaused, channel.Token);

        await channel.WindowHost.Received(Once).AddProjectAsync(project, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).UpdateProjectAsync(change, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).AddExtraForTodayAsync(ExtraRepository, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).RemoveProjectAsync(RemovedRepository, Arg.Any<CancellationToken>());
        await channel.WindowHost.Received(Once).UpdatePauseForAllAsync(IsPaused, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Прохання зупинити застарілий процес доходить разом із версією")]
    public async Task StopOutdated_WhenServerRuns()
    {
        const string version = "0.2.0-beta.1";
        await using TestChannel channel = new();
        channel.StartServer();

        await channel.ControlClient.StopOutdatedAsync(version, channel.Token);

        await channel.HostControl.Received(Once).StopOutdatedAsync(version, Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "DomainException відновлюється з кодом і текстом"), AutoData]
    public async Task SendReplyAsync_WhenHostRefuses(ReplyRequest request)
    {
        const string Reason = "Ліміт на сьогодні вичерпано";
        await using TestChannel channel = new();
        DomainException refusal = new(ErrorCode.LimitReached, Reason);
        channel.AgentHost
            .SendReplyAsync(Arg.Any<ReplyRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(refusal));
        channel.StartServer();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await channel.AgentClient.SendReplyAsync(request, channel.Token));

        Assert.Equal(ErrorCode.LimitReached, exception.Code);
        Assert.Equal(Reason, exception.Message);
    }

    [Fact(DisplayName = "Host не запущено — клієнт піднімає його і виконує запит")]
    public async Task ResetLoginAsync_WhenHostIsNotRunning()
    {
        await using TestChannel channel = new();
        channel.Launcher.When(x => x.Launch()).Do(_ => channel.StartServer());

        await channel.WindowClient.ResetLoginAsync(channel.Token);

        channel.Launcher.Received(Once).Launch();
        await channel.WindowHost.Received(Once).ResetLoginAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Host не піднявся вчасно — HostUnavailable")]
    public async Task ResetLoginAsync_WhenHostDoesNotStart()
    {
        await using TestChannel channel = new();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await channel.WindowClient.ResetLoginAsync(channel.Token));

        Assert.Equal(ErrorCode.HostUnavailable, exception.Code);
        channel.Launcher.Received(Once).Launch();
    }

    [Fact(DisplayName = "Зв'язок урвався після надсилання — невідомо, чи виконано; запит не повторюється")]
    public async Task ResetLoginAsync_WhenConnectionBreaks()
    {
        await using TestChannel channel = new();
        await using NamedPipeServerStream brokenHost = new(
            channel.Options.PipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        Task accepting = brokenHost.WaitForConnectionAsync(channel.Token);

        Task requesting = channel.WindowClient.ResetLoginAsync(channel.Token).AsTask();
        await accepting;
        await ChannelLine.ReadAsync(brokenHost, ChannelLimits.MaximumRequestBytes, channel.Token);
        await brokenHost.DisposeAsync();
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => requesting);

        Assert.Equal(ErrorCode.DeliveryUnknown, exception.Code);
        channel.Launcher.DidNotReceive().Launch();
    }

    [Theory(DisplayName = "Завеликий запит клієнт відхиляє сам"), AutoData]
    public async Task SendReplyAsync_WhenRequestIsTooLarge(ReplyRequest template)
    {
        await using TestChannel channel = new();
        ReplyRequest request = template with { Text = new string('a', ChannelLimits.MaximumRequestBytes) };
        channel.StartServer();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await channel.AgentClient.SendReplyAsync(request, channel.Token));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
