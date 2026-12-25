using System.Runtime.Versioning;

namespace AgentCommunication.Telegram.Secrets.Keychain;

/// <summary>Словник CoreFoundation з описом нашого запису; словник сам утримує додані значення.</summary>
[SupportedOSPlatform("macos")]
internal sealed class KeychainQuery : IDisposable
{
    private const string ServiceName = "AgentCommunication";

    public KeychainQuery(string accountName)
    {
        Handle = NativeCoreFoundation.CreateDictionary();
        AddConstant("kSecClass", "kSecClassGenericPassword");
        AddText("kSecAttrService", ServiceName);
        AddText("kSecAttrAccount", accountName);
    }

    public nint Handle { get; }

    public void AddConstant(string attribute, string value)
    {
        nint constant = NativeSecurity.ReadConstant(value);
        SetAttribute(attribute, constant);
    }

    public void AddTrue(string attribute)
    {
        nint value = NativeCoreFoundation.ReadConstant("kCFBooleanTrue");
        SetAttribute(attribute, value);
    }

    public void AddData(string attribute, byte[] value)
    {
        nint data = NativeCoreFoundation.CreateData(0, value, value.Length);
        SetAttribute(attribute, data);
        NativeCoreFoundation.ReleaseReference(data);
    }

    public void Dispose()
    {
        NativeCoreFoundation.ReleaseReference(Handle);
    }

    private void AddText(string attribute, string value)
    {
        nint text = NativeCoreFoundation.CreateText(value);
        SetAttribute(attribute, text);
        NativeCoreFoundation.ReleaseReference(text);
    }

    private void SetAttribute(string attribute, nint value)
    {
        nint key = NativeSecurity.ReadConstant(attribute);
        NativeCoreFoundation.SetEntry(Handle, key, value);
    }
}
