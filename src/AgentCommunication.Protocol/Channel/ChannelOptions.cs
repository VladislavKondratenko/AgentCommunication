namespace AgentCommunication.Protocol.Channel;

/// <summary>Де шукати фоновий процес і скільки на нього чекати.</summary>
internal sealed record class ChannelOptions
{
    public required string PipeName { get; init; }
    public required string DataFolder { get; init; }
    public required string HostPath { get; init; }
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan StartupTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan RequestReadTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan ResponseWriteTimeout { get; init; } = TimeSpan.FromSeconds(10);
}
