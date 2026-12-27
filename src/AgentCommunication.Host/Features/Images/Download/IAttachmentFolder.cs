using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>
/// Тека тимчасових зображень (X52) і файлів (X59). Файли попереднього запуску стирає перше ж звернення. Чужих файлів і посилань не
/// чіпає; якщо посиланням є сама тека — InvalidInput.
/// </summary>
internal interface IAttachmentFolder
{
    /// <summary>Починає строк життя файла спочатку й повертає повний шлях; null — файла немає або він застарів.</summary>
    public ValueTask<string?> AcquireFileAsync(AttachmentQuery attachment, CancellationToken cancellationToken);

    /// <summary>
    /// Записує файл, звільняє місце за рахунок давніших і повертає повний шлях; null — доки вкладення завантажували,
    /// його повідомлення змінили, тож завантажувати треба знову.
    /// </summary>
    public ValueTask<string?> SaveFileAsync(DownloadedAttachment attachment, CancellationToken cancellationToken);

    /// <summary>Стирає все завантажене з повідомлення, яке змінили чи видалили; зайнятий файл більше не віддається.</summary>
    public ValueTask RemoveFilesAsync(long groupId, long messageId, CancellationToken cancellationToken);

    /// <summary>Стирає застарілі файли, а понад межу обсягу — найдавніші. Зайнятий файл чекає наступного разу.</summary>
    public ValueTask RemoveObsoleteAsync(CancellationToken cancellationToken);
}
