using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram.Secrets;

internal static class Mapper
{
    public static StoredApiKey MapToStoredApiKey(this ApiKey key) =>
        new() { ApiId = key.ApiId, ApiHash = key.ApiHash };
    public static ApiKey MapToApiKey(this StoredApiKey stored) =>
        new() { ApiId = stored.ApiId, ApiHash = stored.ApiHash };
}
