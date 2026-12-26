namespace AgentCommunication.Host.Features.Images.Send;

/// <summary>Читає файл людини, який агент просить надіслати.</summary>
internal interface IImageFileReader
{
    /// <summary>Неповний шлях, відсутній, завеликий чи недоступний файл — DomainException з InvalidInput.</summary>
    public ValueTask<ReadOnlyMemory<byte>> ReadAsync(string path, CancellationToken cancellationToken);
}
