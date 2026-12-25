using System.Collections.Concurrent;
using AgentCommunication.Telegram.Secrets;

namespace AgentCommunication.Telegram.Tests.Mocks;

internal sealed class MemorySecretStore : ISecretStore
{
    private readonly ConcurrentDictionary<SecretKind, byte[]> _secrets = new();

    public Exception? WriteFailure { get; set; }
    public Exception? DeleteFailure { get; set; }

    public bool HasSecret(SecretKind kind) => _secrets.ContainsKey(kind);
    public byte[]? ReadSecret(SecretKind kind) => _secrets.GetValueOrDefault(kind);

    public void WriteSecret(SecretKind kind, byte[] value)
    {
        CheckFailure(WriteFailure);
        _secrets[kind] = value;
    }

    public void DeleteSecret(SecretKind kind)
    {
        CheckFailure(DeleteFailure);
        _secrets.TryRemove(kind, out _);
    }

    private static void CheckFailure(Exception? failure)
    {
        if (failure is not null)
        {
            throw failure;
        }
    }
}
