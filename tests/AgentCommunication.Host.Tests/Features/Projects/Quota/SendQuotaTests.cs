using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Window;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Quota;

public sealed class SendQuotaTests : IDisposable
{
    private const string FolderName = "budget";
    private const int Limit = 3;
    private const int NextMessage = 1;

    private readonly ProjectsSandbox _sandbox = new();

    private ISendQuota Quota => _sandbox.GetService<ISendQuota>();

    private IProjectEditor Editor => _sandbox.GetService<IProjectEditor>();

    [Fact(DisplayName = "Надсилання понад ліміт відхиляється і не рахується")]
    public async Task CheckAndAdd_WhenLimitReached()
    {
        await AddLimitedProjectAsync();
        await SendAsync(Limit);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(NextMessage));

        ProjectSummary project = await GetProjectAsync();
        Assert.Equal(ErrorCode.LimitReached, exception.Code);
        Assert.Equal(Limit, project.SentToday);
    }

    [Fact(DisplayName = "Одночасні надсилання разом не перевищують ліміту")]
    public async Task CheckAndAdd_WhenConcurrent()
    {
        const int attemptCount = 20;
        await AddLimitedProjectAsync();

        Task<bool>[] attempts = [.. Enumerable.Range(0, attemptCount).Select(_ => Task.Run(TrySendAsync))];
        bool[] results = await Task.WhenAll(attempts);

        ProjectSummary project = await GetProjectAsync();
        int sentCount = results.Count(isSent => isSent);
        Assert.Equal(Limit, sentCount);
        Assert.Equal(Limit, project.SentToday);
    }

    [Fact(DisplayName = "Лічильник переживає перезапуск фонового процесу")]
    public async Task CheckAndAdd_WhenRestarted()
    {
        await AddLimitedProjectAsync();
        await SendAsync(Limit);

        _sandbox.ReopenServices();
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(NextMessage));

        Assert.Equal(ErrorCode.LimitReached, exception.Code);
    }

    [Fact(DisplayName = "Лічильник і додаток обнуляються опівночі за місцевим часом, а не за UTC")]
    public async Task CheckAndAdd_WhenLocalMidnightPasses()
    {
        DateTime beforeMidnight = new(2026, 12, 25, 23, 59, 59);
        DateTime midnight = new(2026, 12, 26, 0, 0, 0);
        _sandbox.Clock.SetLocalTime(beforeMidnight);
        await AddLimitedProjectAsync();
        await Editor.AddExtraForTodayAsync(ProjectsSandbox.RepositoryName, CancellationToken.None);
        await SendAsync(Limit);

        ProjectSummary before = await GetProjectAsync();
        _sandbox.Clock.SetLocalTime(midnight);
        ProjectSummary after = await GetProjectAsync();

        Assert.Equal(Limit, before.SentToday);
        Assert.Equal(0, after.SentToday);
        Assert.Equal(0, after.ExtraToday);
    }

    [Fact(DisplayName = "«Додати 10» дозволяє ще десять повідомлень сьогодні")]
    public async Task CheckAndAdd_WhenExtraAdded()
    {
        const int extraCount = 10;
        await AddLimitedProjectAsync();
        await Editor.AddExtraForTodayAsync(ProjectsSandbox.RepositoryName, CancellationToken.None);

        await SendAsync(Limit + extraCount);
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(NextMessage));

        Assert.Equal(ErrorCode.LimitReached, exception.Code);
    }

    [Fact(DisplayName = "На паузі надсилання відхиляється, а після зняття дозволене")]
    public async Task CheckAndAdd_WhenPaused()
    {
        await AddLimitedProjectAsync();
        await Editor.UpdatePauseForAllAsync(isPaused: true, CancellationToken.None);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(NextMessage));
        await Editor.UpdatePauseForAllAsync(isPaused: false, CancellationToken.None);
        await SendAsync(NextMessage);

        ProjectSummary project = await GetProjectAsync();
        Assert.Equal(ErrorCode.Paused, exception.Code);
        Assert.Equal(NextMessage, project.SentToday);
    }

    [Fact(DisplayName = "Попередня перевірка відмовляє на ліміті й паузі, але сама нічого не рахує")]
    public async Task CheckCanSend_WhenLimitIsNearAndPaused()
    {
        await AddLimitedProjectAsync();
        await SendAsync(Limit - NextMessage);

        Quota.CheckCanSend(ProjectsSandbox.GroupId);
        Quota.CheckCanSend(ProjectsSandbox.GroupId);
        ProjectSummary project = await GetProjectAsync();
        await SendAsync(NextMessage);
        DomainException limit = Assert.Throws<DomainException>(() => Quota.CheckCanSend(ProjectsSandbox.GroupId));
        await Editor.UpdatePauseForAllAsync(isPaused: true, CancellationToken.None);
        DomainException pause = Assert.Throws<DomainException>(() => Quota.CheckCanSend(ProjectsSandbox.GroupId));

        Assert.Equal(Limit - NextMessage, project.SentToday);
        Assert.Equal(ErrorCode.LimitReached, limit.Code);
        Assert.Equal(ErrorCode.Paused, pause.Code);
    }

    [Fact(DisplayName = "Група без проєкту не дозволена")]
    public async Task CheckAndAdd_WhenGroupIsUnknown()
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(NextMessage));

        Assert.Equal(ErrorCode.GroupNotAllowed, exception.Code);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private async Task AddLimitedProjectAsync()
    {
        string folder = _sandbox.CreateRepository(FolderName, ProjectsSandbox.RepositoryName);
        NewProject project = new() { Folder = folder, GroupId = ProjectsSandbox.GroupId };
        ProjectChange change = new() { RepositoryName = ProjectsSandbox.RepositoryName, DailyLimit = Limit };

        await Editor.AddProjectAsync(project, CancellationToken.None);
        await Editor.UpdateProjectAsync(change, CancellationToken.None);
    }

    private async Task SendAsync(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await Quota.CheckAndAddAsync(ProjectsSandbox.GroupId, CancellationToken.None);
        }
    }

    private async Task<bool> TrySendAsync()
    {
        try
        {
            await SendAsync(NextMessage);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    private async Task<ProjectSummary> GetProjectAsync()
    {
        IProjectRegistry registry = _sandbox.GetService<IProjectRegistry>();
        IReadOnlyList<ProjectSummary> projects = await registry.GetAllAsync(CancellationToken.None);
        return Assert.Single(projects);
    }
}
