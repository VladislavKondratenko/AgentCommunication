using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace AgentCommunication.Telegram.Secrets.Keychain;

/// <summary>Виклики CoreFoundation, потрібні лише для запитів до Keychain.</summary>
[SupportedOSPlatform("macos")]
internal static class NativeCoreFoundation
{
    private const string Library = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const uint Utf8Encoding = 0x08000100;

    [DllImport(Library, EntryPoint = "CFDataCreate")]
    public static extern nint CreateData(nint allocator, byte[] bytes, nint length);

    [DllImport(Library, EntryPoint = "CFDictionarySetValue")]
    public static extern void SetEntry(nint dictionary, nint key, nint value);

    [DllImport(Library, EntryPoint = "CFRelease")]
    public static extern void ReleaseReference(nint reference);

    public static nint CreateDictionary()
    {
        nint library = NativeLibrary.Load(Library);
        nint function = NativeLibrary.GetExport(library, "CFDictionaryCreateMutable");
        nint keyCallbacks = NativeLibrary.GetExport(library, "kCFTypeDictionaryKeyCallBacks");
        nint valueCallbacks = NativeLibrary.GetExport(library, "kCFTypeDictionaryValueCallBacks");

        CreateDictionaryFunction create = Marshal.GetDelegateForFunctionPointer<CreateDictionaryFunction>(function);
        return create(0, 0, keyCallbacks, valueCallbacks);
    }

    public static nint CreateText(string value)
    {
        byte[] text = Encoding.UTF8.GetBytes($"{value}\0");
        return CreateTextFromBytes(0, text, Utf8Encoding);
    }

    public static byte[] ReadData(nint data)
    {
        nint length = GetDataLength(data);
        byte[] bytes = new byte[length];
        Marshal.Copy(GetDataPointer(data), bytes, 0, bytes.Length);
        return bytes;
    }

    public static nint ReadConstant(string name)
    {
        nint library = NativeLibrary.Load(Library);
        nint address = NativeLibrary.GetExport(library, name);
        return Marshal.ReadIntPtr(address);
    }

    [DllImport(Library, EntryPoint = "CFStringCreateWithCString")]
    private static extern nint CreateTextFromBytes(nint allocator, byte[] text, uint encoding);

    [DllImport(Library, EntryPoint = "CFDataGetLength")]
    private static extern nint GetDataLength(nint data);

    [DllImport(Library, EntryPoint = "CFDataGetBytePtr")]
    private static extern nint GetDataPointer(nint data);
}
