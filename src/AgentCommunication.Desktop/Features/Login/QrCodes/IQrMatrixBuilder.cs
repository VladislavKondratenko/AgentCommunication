namespace AgentCommunication.Desktop.Features.Login.QrCodes;

/// <summary>Перетворює посилання входу на клітинки QR-коду.</summary>
internal interface IQrMatrixBuilder
{
    public QrMatrix Build(string text);
}
