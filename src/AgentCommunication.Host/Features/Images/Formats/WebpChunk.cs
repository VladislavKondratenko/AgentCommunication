namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Блок файла WebP без довжини й байта вирівнювання.</summary>
internal sealed record class WebpChunk
{
    public required string Type { get; init; }
    public required ReadOnlyMemory<byte> Payload { get; init; }
}
