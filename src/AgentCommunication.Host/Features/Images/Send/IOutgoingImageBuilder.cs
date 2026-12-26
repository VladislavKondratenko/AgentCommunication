using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Send;

/// <summary>Готує вміст файла до надсилання: перевіряє формат, прибирає метадані й вирішує, фото це чи файл (X53).</summary>
internal interface IOutgoingImageBuilder
{
    /// <summary>Не PNG, JPEG чи WebP або пошкоджене зображення — DomainException з InvalidInput.</summary>
    public OutgoingImage BuildImage(ReadOnlyMemory<byte> content);
}
