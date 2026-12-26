using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Зразки заявок і повідомлень; людей і груп із такими даними не існує.</summary>
internal static class AgentSamples
{
    public const long ClaimId = 120;
    public const long MessageId = 125;
    public const string AuthorName = "Оля";
    public const string ReplyText = "Чи можна зайти в цю теку завтра?";

    private const long GroupId = 7;
    private const long AuthorId = 42;

    private static readonly DateTimeOffset SentAt = new(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);

    public static Claim BuildClaim(long id)
    {
        return new()
        {
            Id = id,
            AuthorId = AuthorId,
            AuthorName = AuthorName,
            Status = ClaimStatus.Active,
            SentAt = SentAt,
            Details = new() { Summary = "вихід учасника", Zone = ["src/Families"], Branch = "feature/leave" },
        };
    }

    public static InboxMessage BuildMessage(InboxMessageKind kind, string text)
    {
        GroupMessage message = new()
        {
            GroupId = GroupId,
            Id = MessageId,
            AuthorId = AuthorId,
            AuthorName = AuthorName,
            Text = text,
            SentAt = SentAt,
        };

        return new() { Kind = kind, Message = message, IsFromOwner = false };
    }

    public static InboxMessage BuildAttachment(MessageAttachment attachment, string text)
    {
        InboxMessage inbox = BuildMessage(InboxMessageKind.PersonMessage, text);
        GroupMessage message = inbox.Message with { Attachment = attachment };

        return inbox with { Message = message };
    }

    public static InboxMessage BuildReply()
    {
        return BuildMessage(InboxMessageKind.ReplyToClaim, ReplyText);
    }
}
