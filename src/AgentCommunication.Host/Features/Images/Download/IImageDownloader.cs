using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Кладе зображення з групи у тимчасовий файл (X52).</summary>
internal interface IImageDownloader
{
    /// <summary>
    /// Повний шлях до файла. Файл, який ще не застарів, удруге не завантажується, а живе довше; вміст, що не є
    /// зображенням, — InvalidInput.
    /// </summary>
    public ValueTask<string> FetchAsync(AgentChat chat, long messageId, CancellationToken cancellationToken);
}
