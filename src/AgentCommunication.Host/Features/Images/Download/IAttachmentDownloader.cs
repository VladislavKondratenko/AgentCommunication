using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Кладе зображення (X52) чи файл (X59) з групи у тимчасовий файл.</summary>
internal interface IAttachmentDownloader
{
    /// <summary>
    /// Повний шлях до файла. Файл, який ще не застарів, удруге не завантажується, а живе довше. InvalidInput — у
    /// повідомленні немає вкладення саме цього виду або замість зображення прийшло щось інше.
    /// </summary>
    public ValueTask<string> FetchAsync(AttachmentQuery attachment, CancellationToken cancellationToken);
}
