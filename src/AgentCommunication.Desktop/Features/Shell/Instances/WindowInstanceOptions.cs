namespace AgentCommunication.Desktop.Features.Shell.Instances;

/// <summary>Де шукати вже запущене вікно і скільки чекати на його відповідь.</summary>
internal sealed record class WindowInstanceOptions
{
    public required string DataFolder { get; init; }
    public required string PipeName { get; init; }
    // Перше вікно може ще запускатися, тож відповідь приходить не одразу.
    public TimeSpan StartTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan ReplyTimeout { get; init; } = TimeSpan.FromSeconds(2);
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(200);
}
