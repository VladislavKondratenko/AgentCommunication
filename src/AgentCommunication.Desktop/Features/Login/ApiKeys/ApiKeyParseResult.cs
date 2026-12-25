using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

/// <summary>Ключ або причина, чому введене ним не є.</summary>
internal sealed record class ApiKeyParseResult
{
    public ApiKey? Key { get; init; }
    public string? ErrorText { get; init; }
}
