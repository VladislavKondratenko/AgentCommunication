using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Tests.Mocks;

internal static class GroupMessageFactory
{
    public const long AuthorId = 501;
    public const long OtherAuthorId = 502;
    public const string ClaimText = "🤖 Беру: вихід учасника\nЗона: src/Foo\nГілка: feature/leave";

    public static readonly DateTimeOffset SentAt = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private const long GroupId = 900;

    public static GroupMessage BuildMessage(long id, string text)
    {
        return new()
        {
            GroupId = GroupId,
            Id = id,
            AuthorId = AuthorId,
            AuthorName = "Автор",
            Text = text,
            SentAt = SentAt,
        };
    }

    public static GroupMessage BuildReply(long id, long targetId, string text)
    {
        return BuildMessage(id, text) with { ReplyToId = targetId };
    }
}
