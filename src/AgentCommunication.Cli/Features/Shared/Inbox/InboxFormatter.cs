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
    private readonly IAttachmentFormatter _attachments;

    public InboxFormatter(IForeignTextFormatter foreignText, ICommandGuide guide, IAttachmentFormatter attachments)
    {
        _foreignText = foreignText;
        _guide = guide;
        _attachments = attachments;
    }

    public string FormatMessages(IReadOnlyList<InboxMessage> messages, string sessionId)
    {
        IEnumerable<string> parts = messages.Select(x => FormatMessage(x, messages, sessionId));

        return string.Join(LineBreak, [Texts.InboxIntroduction, .. parts]);
    }

    private string FormatMessage(InboxMessage inbox, IReadOnlyList<InboxMessage> shown, string sessionId)
    {
        IReadOnlyList<ForeignField> fields = BuildFields(inbox.Message);
        string header = FormatHeader(inbox);
        IReadOnlyList<string> advice = BuildAdvice(inbox);
        string block = _foreignText.FormatBlock(fields);
        IReadOnlyList<string> attachment = _attachments.BuildLines(inbox.Message, shown, sessionId);
        IReadOnlyList<string> replyHint = BuildReplyHint(inbox, sessionId);

        return string.Join(LineBreak, [header, .. advice, block, .. attachment, .. replyHint]);
    }

    // Порожнє поле лише витрачало б токени; розшифровка — теж чужий текст, тож їй місце в блоці (A5).
    private static IReadOnlyList<ForeignField> BuildFields(GroupMessage message)
    {
        (string Label, string? Text)[] candidates =
        [
            (Texts.FieldAuthor, message.AuthorName),
            (Texts.FieldText, message.Text),
            (Texts.FieldTranscript, message.Attachment?.Transcript),
        ];
        IEnumerable<(string Label, string? Text)> filled = candidates.Where(x => string.IsNullOrWhiteSpace(x.Text) is false);

        return [.. filled.Select(BuildField)];
    }

    private static ForeignField BuildField((string Label, string? Text) field)
    {
        return new() { Label = field.Label, Text = field.Text ?? string.Empty };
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
