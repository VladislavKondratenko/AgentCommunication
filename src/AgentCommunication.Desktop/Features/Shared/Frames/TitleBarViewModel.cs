using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Shared.Frames;

/// <summary>Підписи кнопок вікна: заголовок не перебудовується разом з екраном, тож зміну мови треба сповістити.</summary>
internal sealed class TitleBarViewModel : ObservableObject
{
    public TitleBarViewModel(ILanguageSwitcher languageSwitcher)
    {
        languageSwitcher.Changed += (_, _) => OnPropertyChanged(string.Empty);
    }

    public string MinimizeText => Texts.WindowMinimize;
    public string MaximizeText => Texts.WindowMaximize;
    public string RestoreText => Texts.WindowRestore;
    public string CloseText => Texts.WindowClose;
}
