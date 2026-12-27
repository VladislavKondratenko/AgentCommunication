using System.Globalization;
using System.Resources;

namespace AgentCommunication.Cli.Resources;

/// <summary>
/// Тексти для людини й агента мовою CurrentUICulture (X27). Назва властивості — ключ у Texts.resx і Texts.uk.resx;
/// підстановки вставляє Format.
/// </summary>
internal static class Texts
{
    private static readonly ResourceManager Manager = new(typeof(Texts));

    public static string Help => GetText(nameof(Help));
    public static string Error => GetText(nameof(Error));
    public static string InternalError => GetText(nameof(InternalError));
    public static string Cancelled => GetText(nameof(Cancelled));
    public static string DeliveryUnknown => GetText(nameof(DeliveryUnknown));
    public static string CommandUnknown => GetText(nameof(CommandUnknown));
    public static string OptionUnknown => GetText(nameof(OptionUnknown));
    public static string OptionFlagValue => GetText(nameof(OptionFlagValue));
    public static string OptionValueMissing => GetText(nameof(OptionValueMissing));
    public static string OptionRepeated => GetText(nameof(OptionRepeated));
    public static string OptionMissing => GetText(nameof(OptionMissing));
    public static string PositionalMissing => GetText(nameof(PositionalMissing));
    public static string PositionalExtra => GetText(nameof(PositionalExtra));
    public static string PositionalClaimId => GetText(nameof(PositionalClaimId));
    public static string PositionalMessageId => GetText(nameof(PositionalMessageId));
    public static string PositionalReplyText => GetText(nameof(PositionalReplyText));
    public static string IdInvalid => GetText(nameof(IdInvalid));
    public static string SessionUnknown => GetText(nameof(SessionUnknown));
    public static string SessionIdInvalid => GetText(nameof(SessionIdInvalid));
    public static string ForeignTextStart => GetText(nameof(ForeignTextStart));
    public static string ForeignTextEnd => GetText(nameof(ForeignTextEnd));
    public static string FieldAuthor => GetText(nameof(FieldAuthor));
    public static string FieldText => GetText(nameof(FieldText));
    public static string FieldSummary => GetText(nameof(FieldSummary));
    public static string FieldContext => GetText(nameof(FieldContext));
    public static string FieldZone => GetText(nameof(FieldZone));
    public static string FieldBranch => GetText(nameof(FieldBranch));
    public static string FieldContracts => GetText(nameof(FieldContracts));
    public static string FieldDecisions => GetText(nameof(FieldDecisions));
    public static string FieldRoadmap => GetText(nameof(FieldRoadmap));
    public static string FieldShared => GetText(nameof(FieldShared));
    public static string ClaimArguments => GetText(nameof(ClaimArguments));
    public static string CloseArguments => GetText(nameof(CloseArguments));
    public static string ReplyArguments => GetText(nameof(ReplyArguments));
    public static string ReplyToArguments => GetText(nameof(ReplyToArguments));
    public static string InboxIntroduction => GetText(nameof(InboxIntroduction));
    public static string InboxReplyHint => GetText(nameof(InboxReplyHint));
    public static string InboxHeader => GetText(nameof(InboxHeader));
    public static string InboxOwnReplies => GetText(nameof(InboxOwnReplies));
    public static string KindReply => GetText(nameof(KindReply));
    public static string KindReplyToMessage => GetText(nameof(KindReplyToMessage));
    public static string KindTask => GetText(nameof(KindTask));
    public static string KindOverlap => GetText(nameof(KindOverlap));
    public static string KindPersonMessage => GetText(nameof(KindPersonMessage));
    public static string KindClaimNews => GetText(nameof(KindClaimNews));
    public static string KindOwnerYes => GetText(nameof(KindOwnerYes));
    public static string KindOwnerNo => GetText(nameof(KindOwnerNo));
    public static string KindOther => GetText(nameof(KindOther));
    public static string AuthorOwner => GetText(nameof(AuthorOwner));
    public static string AuthorOther => GetText(nameof(AuthorOther));
    public static string OwnerTaskAdvice => GetText(nameof(OwnerTaskAdvice));
    public static string OtherTaskAdvice => GetText(nameof(OtherTaskAdvice));
    public static string KindTaskAnswer => GetText(nameof(KindTaskAnswer));
    public static string KindAnsweredTask => GetText(nameof(KindAnsweredTask));
    public static string TaskAnswerAdvice => GetText(nameof(TaskAnswerAdvice));
    public static string TaskForOthersAdvice => GetText(nameof(TaskForOthersAdvice));
    public static string TaskChangedAdvice => GetText(nameof(TaskChangedAdvice));
    public static string PersonMessageAdvice => GetText(nameof(PersonMessageAdvice));
    public static string ClaimNewsAdvice => GetText(nameof(ClaimNewsAdvice));
    public static string OwnerYesAdvice => GetText(nameof(OwnerYesAdvice));
    public static string OwnerNoAdvice => GetText(nameof(OwnerNoAdvice));
    public static string FinalReplyAdvice => GetText(nameof(FinalReplyAdvice));
    public static string RepliesFinishedAdvice => GetText(nameof(RepliesFinishedAdvice));
    public static string InboxEmpty => GetText(nameof(InboxEmpty));
    public static string OverlapEarlier => GetText(nameof(OverlapEarlier));
    public static string OverlapLater => GetText(nameof(OverlapLater));
    public static string OverlapFile => GetText(nameof(OverlapFile));
    public static string OverlapContract => GetText(nameof(OverlapContract));
    public static string OverlapDecision => GetText(nameof(OverlapDecision));
    public static string OverlapRoadmap => GetText(nameof(OverlapRoadmap));
    public static string OverlapUnknown => GetText(nameof(OverlapUnknown));
    public static string ClaimHeader => GetText(nameof(ClaimHeader));
    public static string ClaimEdited => GetText(nameof(ClaimEdited));
    public static string ClaimStale => GetText(nameof(ClaimStale));
    public static string SubmitSent => GetText(nameof(SubmitSent));
    public static string SubmitNoOverlaps => GetText(nameof(SubmitNoOverlaps));
    public static string SubmitOverlaps => GetText(nameof(SubmitOverlaps));
    public static string SubmitOverlapsUnknown => GetText(nameof(SubmitOverlapsUnknown));
    public static string CloseKindRequired => GetText(nameof(CloseKindRequired));
    public static string CloseDone => GetText(nameof(CloseDone));
    public static string CloseWithdrawn => GetText(nameof(CloseWithdrawn));
    public static string ClaimsEmpty => GetText(nameof(ClaimsEmpty));
    public static string ReplyEmpty => GetText(nameof(ReplyEmpty));
    public static string ReplyKindConflict => GetText(nameof(ReplyKindConflict));
    public static string ReplySent => GetText(nameof(ReplySent));
    public static string ImageOpenAdvice => GetText(nameof(ImageOpenAdvice));
    public static string FileOpenAdvice => GetText(nameof(FileOpenAdvice));
    public static string FileChangedAdvice => GetText(nameof(FileChangedAdvice));
    public static string ImagePathEmpty => GetText(nameof(ImagePathEmpty));
    public static string ImageCaptionEmpty => GetText(nameof(ImageCaptionEmpty));
    public static string ImageSent => GetText(nameof(ImageSent));
    public static string FieldTranscript => GetText(nameof(FieldTranscript));
    public static string FieldFileName => GetText(nameof(FieldFileName));
    public static string AttachmentImage => GetText(nameof(AttachmentImage));
    public static string AttachmentAlbum => GetText(nameof(AttachmentAlbum));
    public static string AttachmentFile => GetText(nameof(AttachmentFile));
    public static string AttachmentFileAlbum => GetText(nameof(AttachmentFileAlbum));
    public static string AttachmentOther => GetText(nameof(AttachmentOther));
    public static string VoiceTranscribed => GetText(nameof(VoiceTranscribed));
    public static string VoiceUnreadable => GetText(nameof(VoiceUnreadable));
    public static string SizeKilobytes => GetText(nameof(SizeKilobytes));
    public static string SizeMegabytes => GetText(nameof(SizeMegabytes));
    public static string OrchestratorSet => GetText(nameof(OrchestratorSet));
    public static string HookInputEmpty => GetText(nameof(HookInputEmpty));
    public static string HookUnknown => GetText(nameof(HookUnknown));
    public static string SessionGuide => GetText(nameof(SessionGuide));
    public static string SkillAdvice => GetText(nameof(SkillAdvice));
    public static string UpdateAdvice => GetText(nameof(UpdateAdvice));
    public static string SkillPathAdvice => GetText(nameof(SkillPathAdvice));
    public static string ForeignClaimsIntroduction => GetText(nameof(ForeignClaimsIntroduction));
    public static string ForeignClaimsMore => GetText(nameof(ForeignClaimsMore));
    public static string ForeignClaimsUnread => GetText(nameof(ForeignClaimsUnread));
    public static string HostDownWarning => GetText(nameof(HostDownWarning));
    public static string HostSlowWarning => GetText(nameof(HostSlowWarning));
    public static string PromptReminder => GetText(nameof(PromptReminder));

    public static string Format(string template, params ReadOnlySpan<object?> values)
    {
        return string.Format(CultureInfo.InvariantCulture, template, values);
    }

    private static string GetText(string key)
    {
        return Manager.GetString(key) ?? throw new MissingManifestResourceException(key);
    }
}
