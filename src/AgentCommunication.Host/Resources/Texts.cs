using System.Globalization;
using System.Resources;

namespace AgentCommunication.Host.Resources;

/// <summary>
/// Тексти для людини мовою CurrentUICulture (X27). Назва властивості — ключ у Texts.resx і Texts.uk.resx; підстановки
/// вставляє Format.
/// </summary>
internal static class Texts
{
    private static readonly ResourceManager Manager = new(typeof(Texts));

    public static string Claims_ClaimNotFound => GetText(nameof(Claims_ClaimNotFound));
    public static string Claims_ConnectionFailed => GetText(nameof(Claims_ConnectionFailed));
    public static string Claims_AgreementAlreadySent => GetText(nameof(Claims_AgreementAlreadySent));
    public static string Claims_DialogFinished => GetText(nameof(Claims_DialogFinished));
    public static string Claims_HistoryNotRead => GetText(nameof(Claims_HistoryNotRead));
    public static string Claims_NotConnected => GetText(nameof(Claims_NotConnected));
    public static string Claims_OwnedByOtherUser => GetText(nameof(Claims_OwnedByOtherUser));
    public static string Claims_QuestionHint => GetText(nameof(Claims_QuestionHint));
    public static string Claims_ReplyIsClaim => GetText(nameof(Claims_ReplyIsClaim));
    public static string Claims_ReplyIsClosing => GetText(nameof(Claims_ReplyIsClosing));
    public static string Claims_StateBroken => GetText(nameof(Claims_StateBroken));
    public static string Claims_StillConnecting => GetText(nameof(Claims_StillConnecting));
    public static string Delivery_OrchestratorTaken => GetText(nameof(Delivery_OrchestratorTaken));
    public static string Delivery_ProjectNotFound => GetText(nameof(Delivery_ProjectNotFound));
    public static string Delivery_TaskNotWaiting => GetText(nameof(Delivery_TaskNotWaiting));
    public static string Delivery_TaskUnansweredByOther => GetText(nameof(Delivery_TaskUnansweredByOther));
    public static string Delivery_TaskUnconfirmed => GetText(nameof(Delivery_TaskUnconfirmed));
    public static string Delivery_TaskWithoutChat => GetText(nameof(Delivery_TaskWithoutChat));
    public static string Delivery_TaskWithoutOrchestrator => GetText(nameof(Delivery_TaskWithoutOrchestrator));
    public static string Delivery_WakeReminder => GetText(nameof(Delivery_WakeReminder));
    public static string Delivery_WakeSignal => GetText(nameof(Delivery_WakeSignal));
    public static string Images_CaptionEmpty => GetText(nameof(Images_CaptionEmpty));
    public static string Images_CaptionIsTask => GetText(nameof(Images_CaptionIsTask));
    public static string Images_Damaged => GetText(nameof(Images_Damaged));
    public static string Images_FileNotFound => GetText(nameof(Images_FileNotFound));
    public static string Images_FileTooLarge => GetText(nameof(Images_FileTooLarge));
    public static string Images_FileUnreadable => GetText(nameof(Images_FileUnreadable));
    public static string Images_FolderLinked => GetText(nameof(Images_FolderLinked));
    public static string Images_NotImage => GetText(nameof(Images_NotImage));
    public static string Images_PathNotFull => GetText(nameof(Images_PathNotFull));
    public static string DailyLimitTooSmall => GetText(nameof(DailyLimitTooSmall));
    public static string GroupAlreadyUsed => GetText(nameof(GroupAlreadyUsed));
    public static string GroupNotConnected => GetText(nameof(GroupNotConnected));
    public static string GroupNotFound => GetText(nameof(GroupNotFound));
    public static string GroupNotSupergroup => GetText(nameof(GroupNotSupergroup));
    public static string LimitReached => GetText(nameof(LimitReached));
    public static string ProjectAlreadyAdded => GetText(nameof(ProjectAlreadyAdded));
    public static string ProjectNotConnected => GetText(nameof(ProjectNotConnected));
    public static string ProjectPaused => GetText(nameof(ProjectPaused));
    public static string ProjectsFileBroken => GetText(nameof(ProjectsFileBroken));
    public static string RepositoryNotFound => GetText(nameof(RepositoryNotFound));
    public static string FileBusy => GetText(nameof(FileBusy));
    public static string FileTracked => GetText(nameof(FileTracked));
    public static string GitFolderForeign => GetText(nameof(GitFolderForeign));
    public static string GitFormatUnsupported => GetText(nameof(GitFormatUnsupported));
    public static string GitIndexUnreadable => GetText(nameof(GitIndexUnreadable));
    public static string HookProgramNotFound => GetText(nameof(HookProgramNotFound));
    public static string HookSettingsBroken => GetText(nameof(HookSettingsBroken));
    public static string HookSettingsLinked => GetText(nameof(HookSettingsLinked));
    public static string SkillForeign => GetText(nameof(SkillForeign));
    public static string SkillLinked => GetText(nameof(SkillLinked));
    public static string SkillSourceNotFound => GetText(nameof(SkillSourceNotFound));

    public static string Format(string template, params ReadOnlySpan<object?> values)
    {
        return string.Format(CultureInfo.InvariantCulture, template, values);
    }

    private static string GetText(string key)
    {
        return Manager.GetString(key) ?? throw new MissingManifestResourceException(key);
    }
}
