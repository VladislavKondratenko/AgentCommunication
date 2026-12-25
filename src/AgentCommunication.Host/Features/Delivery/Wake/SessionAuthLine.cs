namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Перший рядок у каналі чату: доводить право писати в нього.</summary>
internal sealed record class SessionAuthLine
{
    private const string AuthType = "auth";

    public string Type => AuthType;
    public required string Token { get; init; }

    public override string ToString()
    {
        return nameof(SessionAuthLine);
    }
}
