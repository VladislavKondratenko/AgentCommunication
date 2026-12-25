namespace AgentCommunication.Desktop.Features.Login.QrCodes;

/// <summary>Клітинки QR-коду без полів довкола; DarkCells — за рядками, зліва направо.</summary>
internal sealed record class QrMatrix
{
    public required int Size { get; init; }
    public required IReadOnlyList<bool> DarkCells { get; init; }
}
