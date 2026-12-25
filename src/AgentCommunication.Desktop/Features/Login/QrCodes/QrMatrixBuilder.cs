using QRCoder;

namespace AgentCommunication.Desktop.Features.Login.QrCodes;

internal sealed class QrMatrixBuilder : IQrMatrixBuilder
{
    // QRCoder додає поле в 4 клітинки з кожного боку; у вікні поле задає розмітка.
    private const int QuietZone = 4;

    public QrMatrix Build(string text)
    {
        using QRCodeGenerator generator = new();
        using QRCodeData data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.L);
        int size = data.ModuleMatrix.Count - (QuietZone * 2);

        List<bool> darkCells = [];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                darkCells.Add(data.ModuleMatrix[row + QuietZone][column + QuietZone]);
            }
        }

        return new() { Size = size, DarkCells = darkCells };
    }
}
