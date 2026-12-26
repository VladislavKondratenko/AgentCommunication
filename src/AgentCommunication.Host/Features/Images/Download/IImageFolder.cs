using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>
/// Тека тимчасових зображень (X52). Файли попереднього запуску стирає перше ж звернення. Чужих файлів і посилань не
/// чіпає; якщо посиланням є сама тека — InvalidInput.
/// </summary>
internal interface IImageFolder
{
    /// <summary>Починає строк життя файла спочатку й повертає повний шлях; null — файла немає або він застарів.</summary>
    public ValueTask<string?> AcquireFileAsync(ImageQuery image, CancellationToken cancellationToken);

    /// <summary>
    /// Записує файл, звільняє місце за рахунок давніших і повертає повний шлях; null — доки зображення завантажували,
    /// його повідомлення змінили, тож завантажувати треба знову.
    /// </summary>
    public ValueTask<string?> SaveFileAsync(DownloadedImage image, CancellationToken cancellationToken);

    /// <summary>Стирає файл, повідомлення якого змінили чи видалили; зайнятий файл більше не віддається.</summary>
    public ValueTask RemoveFileAsync(ImageQuery image, CancellationToken cancellationToken);

    /// <summary>Стирає застарілі файли, а понад межу обсягу — найдавніші. Зайнятий файл чекає наступного разу.</summary>
    public ValueTask RemoveObsoleteAsync(CancellationToken cancellationToken);
}
