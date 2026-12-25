using System.Globalization;
using AgentCommunication.Cli.Features.Shared.ForeignText;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Inbox;

internal sealed class InboxFormatter : IInboxFormatter
{
    private const char LineBreak = '\n';
    private const int LastButOneReply = DialogLimits.MaximumReplies - 1;

    private readonly IForeignTextFormatter _foreignText;
    private readonly ICommandGuide _guide;

    public InboxFormatter(IForeignTextFormatter foreignText, ICommandGuide guide)
    {
        _foreignText = foreignText;
        _guide = guide;
    }

    public string FormatMessages(IReadOnlyList<InboxMessage> messages, string sessionId)
    {
        IEnumerable<string> parts = messages.Select(x => FormatMessage(x, sessionId));

        return string.Join(LineBreak, [Texts.InboxIntroduction, .. parts]);
    }

    private string FormatMessage(InboxMessage inbox, string sessionId)
    {
        List<ForeignField> fields =
        [
            new() { Label = Texts.FieldAuthor, Text = inbox.Message.AuthorName },
            new() { Label = Texts.FieldText, Text = inbox.Message.Text },
        ];
        string header = FormatHeader(inbox);
        IReadOnlyList<string> advice = BuildAdvice(inbox);
        string block = _foreignText.FormatBlock(fields);
        IReadOnlyList<string> replyHint = BuildReplyHint(inbox, sessionId);

        return string.Join(LineBreak, [header, .. advice, block, .. replyHint]);
    }

    // Без готової команди там, де відповідь зайва або вже не надішлеться: рядок лише витрачав би токени.
    private IReadOnlyList<string> BuildReplyHint(InboxMessage inbox, string sessionId)
    {
        if (inbox is { Kind: InboxMessageKind.ClaimNews } or { OwnReplyCount: >= DialogLimits.MaximumReplies })
        {
            return [];
        }

        string replyLine = _guide.BuildReplyLineTo(sessionId, inbox.Message.Id);

        return [Texts.Format(Texts.InboxReplyHint, replyLine)];
    }

    // Те, що перевірила утиліта (id, власник, час), стоїть поза чужим блоком: текст повідомлення його не підробить.
    private static string FormatHeader(InboxMessage inbox)
    {
        GroupMessage message = inbox.Message;
        string kind = inbox.Kind switch
        {
            InboxMessageKind.ReplyToClaim => Texts.KindReply,
            InboxMessageKind.ReplyToMessage => Texts.KindReplyToMessage,
            InboxMessageKind.Task => Texts.KindTask,
            InboxMessageKind.OverlappingClaim => Texts.KindOverlap,
            InboxMessageKind.PersonMessage => Texts.KindPersonMessage,
            InboxMessageKind.ClaimNews => Texts.KindClaimNews,
            _ => Texts.KindOther,
        };
        string author = inbox.IsFromOwner ? Texts.AuthorOwner : Texts.AuthorOther;
        string time = message.SentAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        string header = Texts.Format(Texts.InboxHeader, message.Id, kind, author, message.AuthorId, time);
        string replyCount = inbox.OwnReplyCount == 0
            ? string.Empty
            : Texts.Format(Texts.InboxOwnReplies, inbox.OwnReplyCount, DialogLimits.MaximumReplies);

        return $"{header}{replyCount}";
    }

    private static IReadOnlyList<string> BuildAdvice(InboxMessage inbox)
    {
        IReadOnlyList<string> kindAdvice = inbox switch
        {
            { Kind: InboxMessageKind.Task, IsFromOwner: true } => [Texts.OwnerTaskAdvice],
            { Kind: InboxMessageKind.Task } => [Texts.OtherTaskAdvice],
            { Kind: InboxMessageKind.PersonMessage } => [Texts.PersonMessageAdvice],
            { Kind: InboxMessageKind.ClaimNews } => [Texts.ClaimNewsAdvice],
            _ => [],
        };
        IReadOnlyList<string> limitAdvice = inbox.OwnReplyCount switch
        {
            >= DialogLimits.MaximumReplies => [Texts.RepliesFinishedAdvice],
            LastButOneReply => [Texts.FinalReplyAdvice],
            _ => [],
        };

        return [.. kindAdvice, .. limitAdvice];
    }
}
