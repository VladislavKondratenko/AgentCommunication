using System.Security.Cryptography;
using System.Text.Json;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Secrets;

internal sealed class SavedLogin : ISavedLogin
{
    private readonly ISecretStore _store;

    public SavedLogin(ISecretStore store)
    {
        _store = store;
    }

    public bool HasSession => _store.HasSecret(SecretKind.Session);

    public ApiKey? ReadKey()
    {
        byte[]? content = ReadSecret(SecretKind.ApiKey);
        if (content is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<StoredApiKey>(content)?.MapToApiKey();
        }
        catch (JsonException)
        {
            throw CreateUnreadable();
        }
    }

    public void WriteKey(ApiKey key)
    {
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(key.MapToStoredApiKey());
        UpdateStore(() => _store.WriteSecret(SecretKind.ApiKey, content), NoticeCode.StorageFailed);
    }

    public byte[]? ReadSession() => ReadSecret(SecretKind.Session);

    public void WriteSession(byte[] session)
    {
        UpdateStore(() => _store.WriteSecret(SecretKind.Session, session), NoticeCode.StorageFailed);
    }

    public void DeleteSession()
    {
        UpdateStore(() => _store.DeleteSecret(SecretKind.Session), NoticeCode.SessionNotDeleted);
    }

    private static GatewayException CreateUnreadable() =>
        new(GatewayFailure.Rejected, NoticeCode.SavedLoginUnreadable);

    private static void UpdateStore(Action change, NoticeCode failureCode)
    {
        try
        {
            change();
        }
        catch (Exception exception) when (IsDiskFailure(exception) || exception is CryptographicException)
        {
            throw new GatewayException(GatewayFailure.Storage, failureCode);
        }
    }

    private static bool IsDiskFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException;

    private byte[]? ReadSecret(SecretKind kind)
    {
        try
        {
            return _store.ReadSecret(kind);
        }
        catch (CryptographicException)
        {
            throw CreateUnreadable();
        }
        catch (Exception exception) when (IsDiskFailure(exception))
        {
            throw new GatewayException(GatewayFailure.Storage, NoticeCode.StorageFailed);
        }
    }
}
