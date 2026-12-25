using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;

namespace AgentCommunication.Desktop.Tests.Screens;

/// <summary>Знімки екранів для порівняння з макетом; без змінної середовища на диск нічого не пише.</summary>
internal static class ScreenShots
{
    private const string FolderVariable = "AGENTCOMM_SCREENSHOTS_FOLDER";

    public static void Save(Window window, string name)
    {
        string? folder = Environment.GetEnvironmentVariable(FolderVariable);
        if (string.IsNullOrEmpty(folder))
        {
            return;
        }

        Directory.CreateDirectory(folder);
        using Bitmap? frame = window.CaptureRenderedFrame();
        string path = Path.Combine(folder, $"{name}.png");
        frame?.Save(path, new PngBitmapEncoderOptions());
    }
}
