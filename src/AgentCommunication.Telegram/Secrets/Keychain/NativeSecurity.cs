using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AgentCommunication.Telegram.Secrets.Keychain;

/// <summary>Виклики Security.framework. Через них, а не через команду `security`: аргументи процесу видно іншим.</summary>
[SupportedOSPlatform("macos")]
internal static class NativeSecurity
{
    public const int Success = 0;
    public const int ItemNotFound = -25300;

    private const string Library = "/System/Library/Frameworks/Security.framework/Security";

    [DllImport(Library, EntryPoint = "SecItemAdd")]
    public static extern int AddItem(nint attributes, nint result);

    [DllImport(Library, EntryPoint = "SecItemCopyMatching")]
    public static extern int FindItem(nint query, out nint result);

    // Назви атрибутів — експортовані змінні з вказівником на рядок CoreFoundation.
    public static nint ReadConstant(string name)
    {
        nint library = NativeLibrary.Load(Library);
        nint address = NativeLibrary.GetExport(library, name);
        return Marshal.ReadIntPtr(address);
    }
}
