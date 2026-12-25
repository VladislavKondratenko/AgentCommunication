using Avalonia.Controls;
using Avalonia.Controls.Chrome;

namespace AgentCommunication.Desktop.Features.Shared.Frames;

internal sealed class WindowFrame : IWindowFrame
{
    // Відступи вмісту під смугою заголовка задають стилі за цими класами вікна (Styles/Elements.axaml).
    private const string TitleBarClass = "title-bar";
    private const string OwnButtonsClass = "own-buttons";
    private const string NativeButtonsClass = "native-buttons";

    private readonly IWindowPlatform _platform;
    private readonly TitleBarViewModel _titleBarViewModel;

    public WindowFrame(IWindowPlatform platform, TitleBarViewModel titleBarViewModel)
    {
        _platform = platform;
        _titleBarViewModel = titleBarViewModel;
    }

    public void Apply(Window window, TitleBar titleBar)
    {
        titleBar.DataContext = _titleBarViewModel;
        window.ExtendClientAreaToDecorationsHint = true;
        // Avalonia домальовує поверх вмісту власні назву й кнопки; у нас свої.
        WindowDrawnDecorations.SetTitleBarDecorations(window, TitleBarDecorations.None);
        bool hasOwnButtons = _platform.HasNativeButtons is false;
        if (hasOwnButtons)
        {
            window.ExtendClientAreaTitleBarHeightHint = TitleBar.StripHeight;
        }

        window.Classes.Set(NativeButtonsClass, _platform.HasNativeButtons);
        window.Classes.Set(OwnButtonsClass, hasOwnButtons);
        window.PropertyChanged += (_, args) =>
        {
            if (args.Property == Window.WindowStateProperty)
            {
                UpdateState(window);
            }
        };
        UpdateState(window);
    }

    // На весь екран рідних кнопок macOS не видно, тож і місця під них не треба.
    private static void UpdateState(Window window)
    {
        window.Classes.Set(TitleBarClass, window.WindowState != WindowState.FullScreen);
    }
}
