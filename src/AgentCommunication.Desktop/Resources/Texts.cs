using System.Globalization;
using System.Resources;

namespace AgentCommunication.Desktop.Resources;

/// <summary>Тексти вікна мовою, чинною на мить читання (X27); у коді рядків для людини немає.</summary>
internal static class Texts
{
    private static readonly ResourceManager Manager = new(typeof(Texts));

    public static string UnexpectedError => Get(nameof(UnexpectedError));
    public static string ActionCancelled => Get(nameof(ActionCancelled));
    public static string Next => Get(nameof(Next));
    public static string Back => Get(nameof(Back));
    public static string Cancel => Get(nameof(Cancel));
    public static string Change => Get(nameof(Change));
    public static string Save => Get(nameof(Save));
    public static string TryAgain => Get(nameof(TryAgain));
    public static string ShowSecret => Get(nameof(ShowSecret));
    public static string KeyTitle => Get(nameof(KeyTitle));
    public static string KeyHint => Get(nameof(KeyHint));
    public static string KeyGet => Get(nameof(KeyGet));
    public static string KeyHashPlaceholder => Get(nameof(KeyHashPlaceholder));
    public static string KeyHelp => Get(nameof(KeyHelp));
    public static string KeyHelpSignIn => Get(nameof(KeyHelpSignIn));
    public static string KeyHelpOpenTools => Get(nameof(KeyHelpOpenTools));
    public static string KeyHelpAppTitle => Get(nameof(KeyHelpAppTitle));
    public static string KeyHelpShortName => Get(nameof(KeyHelpShortName));
    public static string KeyHelpCreate => Get(nameof(KeyHelpCreate));
    public static string KeyCopyAppTitle => Get(nameof(KeyCopyAppTitle));
    public static string KeyCopyShortName => Get(nameof(KeyCopyShortName));
    public static string KeyCopied => Get(nameof(KeyCopied));
    public static string KeyInvalidId => Get(nameof(KeyInvalidId));
    public static string KeyInvalidHash => Get(nameof(KeyInvalidHash));
    public static string KeyLinkError => Get(nameof(KeyLinkError));
    public static string QrTitle => Get(nameof(QrTitle));
    public static string QrPathSettings => Get(nameof(QrPathSettings));
    public static string QrPathDevices => Get(nameof(QrPathDevices));
    public static string QrPathLink => Get(nameof(QrPathLink));
    public static string QrHint => Get(nameof(QrHint));
    public static string QrName => Get(nameof(QrName));
    public static string QrUsePhone => Get(nameof(QrUsePhone));
    public static string PhoneTitle => Get(nameof(PhoneTitle));
    public static string PhoneHint => Get(nameof(PhoneHint));
    public static string PhoneLabel => Get(nameof(PhoneLabel));
    public static string PhoneInvalid => Get(nameof(PhoneInvalid));
    public static string CodeTitle => Get(nameof(CodeTitle));
    public static string CodeHint => Get(nameof(CodeHint));
    public static string CodeLabel => Get(nameof(CodeLabel));
    public static string CodeInvalid => Get(nameof(CodeInvalid));
    public static string PasswordTitle => Get(nameof(PasswordTitle));
    public static string PasswordHint => Get(nameof(PasswordHint));
    public static string PasswordLabel => Get(nameof(PasswordLabel));
    public static string PasswordInvalid => Get(nameof(PasswordInvalid));
    public static string SignIn => Get(nameof(SignIn));
    public static string ConnectingTitle => Get(nameof(ConnectingTitle));
    public static string ConnectingHint => Get(nameof(ConnectingHint));
    public static string FailedTitle => Get(nameof(FailedTitle));
    public static string FailedRestart => Get(nameof(FailedRestart));
    public static string OtherKey => Get(nameof(OtherKey));
    public static string FailedHint => Get(nameof(FailedHint));
    public static string UnavailableTitle => Get(nameof(UnavailableTitle));
    public static string Projects => Get(nameof(Projects));
    public static string NoProjects => Get(nameof(NoProjects));
    public static string AddProject => Get(nameof(AddProject));
    public static string Reconnecting => Get(nameof(Reconnecting));
    public static string Disconnected => Get(nameof(Disconnected));
    public static string CurrentPage => Get(nameof(CurrentPage));
    public static string EmptyTitle => Get(nameof(EmptyTitle));
    public static string EmptyHint => Get(nameof(EmptyHint));
    public static string NewProjectTitle => Get(nameof(NewProjectTitle));
    public static string Repository => Get(nameof(Repository));
    public static string RepositoryHint => Get(nameof(RepositoryHint));
    public static string PickFolder => Get(nameof(PickFolder));
    public static string PickFolderTitle => Get(nameof(PickFolderTitle));
    public static string GroupPickerTitle => Get(nameof(GroupPickerTitle));
    public static string GroupPickerHint => Get(nameof(GroupPickerHint));
    public static string GroupSearch => Get(nameof(GroupSearch));
    public static string GroupSearchName => Get(nameof(GroupSearchName));
    public static string GroupSuggested => Get(nameof(GroupSuggested));
    public static string GroupsEmpty => Get(nameof(GroupsEmpty));
    public static string ReachableChats => Get(nameof(ReachableChats));
    public static string ReachableChatsHint => Get(nameof(ReachableChatsHint));
    public static string ReachableChatsBusy => Get(nameof(ReachableChatsBusy));
    public static string ReachableChatsOrchestrator => Get(nameof(ReachableChatsOrchestrator));
    public static string ReachableChatsWaiting => Get(nameof(ReachableChatsWaiting));
    public static string Orchestrator => Get(nameof(Orchestrator));
    public static string OrchestratorReachable => Get(nameof(OrchestratorReachable));
    public static string OrchestratorUnreachable => Get(nameof(OrchestratorUnreachable));
    public static string OrchestratorNone => Get(nameof(OrchestratorNone));
    public static string ReachableChatsNone => Get(nameof(ReachableChatsNone));
    public static string GroupsLoading => Get(nameof(GroupsLoading));
    public static string GroupsRefresh => Get(nameof(GroupsRefresh));
    public static string GroupNotSupergroup => Get(nameof(GroupNotSupergroup));
    public static string GroupConversionNote => Get(nameof(GroupConversionNote));
    public static string GroupConvert => Get(nameof(GroupConvert));
    public static string GroupConverting => Get(nameof(GroupConverting));
    public static string GroupConversionConfirmText => Get(nameof(GroupConversionConfirmText));
    public static string StateWorking => Get(nameof(StateWorking));
    public static string StateNearLimit => Get(nameof(StateNearLimit));
    public static string StateLimitReached => Get(nameof(StateLimitReached));
    public static string StatePaused => Get(nameof(StatePaused));
    public static string NoteNearLimit => Get(nameof(NoteNearLimit));
    public static string NoteLimitReached => Get(nameof(NoteLimitReached));
    public static string NotePaused => Get(nameof(NotePaused));
    public static string SentToday => Get(nameof(SentToday));
    public static string AddExtra => Get(nameof(AddExtra));
    public static string Resume => Get(nameof(Resume));
    public static string DailyLimit => Get(nameof(DailyLimit));
    public static string DailyLimitHint => Get(nameof(DailyLimitHint));
    public static string Less => Get(nameof(Less));
    public static string More => Get(nameof(More));
    public static string Pause => Get(nameof(Pause));
    public static string PauseHint => Get(nameof(PauseHint));
    public static string Hooks => Get(nameof(Hooks));
    public static string HooksHint => Get(nameof(HooksHint));
    public static string Group => Get(nameof(Group));
    public static string RemoveProject => Get(nameof(RemoveProject));
    public static string Remove => Get(nameof(Remove));
    public static string Connected => Get(nameof(Connected));
    public static string AccountHint => Get(nameof(AccountHint));
    public static string SignOut => Get(nameof(SignOut));
    public static string SignOutConfirmTitle => Get(nameof(SignOutConfirmTitle));
    public static string SignOutConfirmText => Get(nameof(SignOutConfirmText));
    public static string Key => Get(nameof(Key));
    public static string ReplaceKey => Get(nameof(ReplaceKey));
    public static string ReplaceKeyConfirmTitle => Get(nameof(ReplaceKeyConfirmTitle));
    public static string ReplaceKeyConfirmText => Get(nameof(ReplaceKeyConfirmText));
    public static string PauseForAll => Get(nameof(PauseForAll));
    public static string PauseForAllHint => Get(nameof(PauseForAllHint));
    public static string Language => Get(nameof(Language));
    public static string LanguageHint => Get(nameof(LanguageHint));
    public static string LanguageSystem => Get(nameof(LanguageSystem));
    public static string Theme => Get(nameof(Theme));
    public static string ThemeHint => Get(nameof(ThemeHint));
    public static string ThemeSystem => Get(nameof(ThemeSystem));
    public static string ThemeLight => Get(nameof(ThemeLight));
    public static string ThemeDark => Get(nameof(ThemeDark));
    public static string WindowMinimize => Get(nameof(WindowMinimize));
    public static string WindowMaximize => Get(nameof(WindowMaximize));
    public static string WindowRestore => Get(nameof(WindowRestore));
    public static string WindowClose => Get(nameof(WindowClose));
    public static string SignInNeeded => Get(nameof(SignInNeeded));
    public static string TrayOpen => Get(nameof(TrayOpen));
    public static string TrayExit => Get(nameof(TrayExit));
    public static string UpdateHint => Get(nameof(UpdateHint));
    public static string UpdateNow => Get(nameof(UpdateNow));
    public static string UpdateLater => Get(nameof(UpdateLater));
    public static string UpdateInstalling => Get(nameof(UpdateInstalling));
    public static string UpdateFailed => Get(nameof(UpdateFailed));

    public static string FormatGroupPageTitle(object value) => Format("GroupPageTitle", value);
    public static string FormatGroupConversionConfirmTitle(object value) => Format("GroupConversionConfirmTitle", value);
    public static string FormatMemberCountOne(object value) => Format("MemberCountOne", value);
    public static string FormatMemberCountFew(object value) => Format("MemberCountFew", value);
    public static string FormatMemberCountMany(object value) => Format("MemberCountMany", value);
    public static string FormatOfCapacity(object value) => Format("OfCapacity", value);
    public static string FormatUsageShort(object first, object second) => Format("UsageShort", first, second);
    public static string FormatRecentChats(object count, object minutes) => Format("RecentChats", count, minutes);
    public static string FormatRecentChatsNow(object count) => Format("RecentChatsNow", count);
    public static string FormatLeftToday(object value) => Format("LeftToday", value);
    public static string FormatRemoveConfirmTitle(object value) => Format("RemoveConfirmTitle", value);
    public static string FormatRemoveConfirmText(object value) => Format("RemoveConfirmText", value);
    public static string FormatVersion(object value) => Format("Version", value);
    public static string FormatUpdateTitle(object value) => Format("UpdateTitle", value);
    public static string FormatUpdateDownloading(object value) => Format("UpdateDownloading", value);

    private static string Get(string key)
    {
        return Manager.GetString(key, CultureInfo.CurrentUICulture)
            ?? throw new MissingManifestResourceException($"Немає тексту {key}.");
    }

    private static string Format(string key, params object[] values)
    {
        return string.Format(CultureInfo.CurrentCulture, Get(key), values);
    }
}
