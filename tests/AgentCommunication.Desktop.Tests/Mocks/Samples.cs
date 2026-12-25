using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Tests.Mocks;

/// <summary>Вигадані дані макета; справжніх акаунтів, груп і ключів тут немає.</summary>
internal static class Samples
{
    public const string Bookstore = "owner/Bookstore";
    public const string Journal = "owner/Journal";
    public const string Research = "owner/Warehouse";
    public const string ApiId = "1234567";
    public const string ApiHash = "0123456789abcdef0123456789abcdef";
    public const string QrLoginUrl = "tg://login?token=AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA";
    public const long BookstoreGroupId = 1;
    public const long BasicGroupId = 4;

    public static IReadOnlyList<ProjectSummary> Projects { get; } =
    [
        new()
        {
            RepositoryName = Bookstore, Folder = @"D:\Bookstore", GroupId = BookstoreGroupId, GroupTitle = "Bookstore — агенти",
            DailyLimit = 50, ExtraToday = 0, SentToday = 14, IsPaused = false, AreHooksInstalled = true,
            ReachableChatCount = 2,
        },
        new()
        {
            RepositoryName = Journal, Folder = @"D:\Journal", GroupId = 2, GroupTitle = "Journal — агенти",
            DailyLimit = 50, ExtraToday = 0, SentToday = 46, IsPaused = false, AreHooksInstalled = true,
            RecentChatCount = 1, MinutesSinceRecentChat = 2,
        },
        new()
        {
            RepositoryName = Research, Folder = @"D:\WorkSpace\Warehouse", GroupId = 3, GroupTitle = "Warehouse",
            DailyLimit = 30, ExtraToday = 0, SentToday = 3, IsPaused = true,
        },
    ];

    public static IReadOnlyList<GroupSummary> Groups { get; } =
    [
        new() { Id = 5, Title = "Книжковий клуб", MemberCount = 18, IsSupergroup = true },
        new() { Id = BasicGroupId, Title = "Bookstore обговорення", MemberCount = 5, IsSupergroup = false },
        new() { Id = 3, Title = "Warehouse", MemberCount = 4, IsSupergroup = true },
        new() { Id = 2, Title = "Journal — агенти", MemberCount = 3, IsSupergroup = true },
        new() { Id = BookstoreGroupId, Title = "Bookstore — агенти", MemberCount = 2, IsSupergroup = true },
    ];

    public static RepositoryInfo Repository { get; } = new() { Name = Bookstore, Folder = @"D:\Bookstore" };

    public static ConnectionStatus BuildStatus(ConnectionState state)
    {
        bool isConnected = state == ConnectionState.Connected;
        return new()
        {
            State = state,
            QrLoginUrl = state == ConnectionState.WaitingForQrScan ? QrLoginUrl : null,
            AccountName = isConnected ? "@example" : null,
            MaskedApiId = isConnected ? "1234•••" : null,
        };
    }

    public static HostSnapshot BuildConnected(params ProjectSummary[] projects)
    {
        return new() { Connection = BuildStatus(ConnectionState.Connected), Projects = projects };
    }
}
