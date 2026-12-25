using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Помилка обгортки над бібліотекою; винятку бібліотеки всередині немає навмисно (A3).</summary>
internal sealed class GatewayException(GatewayFailure failure, NoticeCode code) : Exception($"{failure}: {code}")
{
    public GatewayFailure Failure { get; } = failure;
    public string? Detail { get; init; }
    public Notice Notice => new() { Code = code, Detail = Detail };
    public TimeSpan RetryAfter { get; init; }
}
