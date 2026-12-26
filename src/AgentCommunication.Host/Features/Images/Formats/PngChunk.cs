namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Блок файла PNG.</summary>
internal sealed record class PngChunk
{
    public required string Type { get; init; }
    /// <summary>Усе разом із довжиною, назвою й контрольною сумою.</summary>
    public required ReadOnlyMemory<byte> Content { get; init; }
    public required ReadOnlyMemory<byte> Payload { get; init; }
}
