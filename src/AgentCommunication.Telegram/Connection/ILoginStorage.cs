using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Зміни збереженого входу; збій диска людина бачить у стані з'єднання, а не лише у відповіді на команду.</summary>
internal interface ILoginStorage
{
    /// <summary>
    /// Завершує сеанс у Telegram, зупиняє з'єднання й видаляє сесію. Скасувати не можна: покинутий посередині вихід
    /// лишив би сесію на диску. Повертає пояснення, якщо Telegram про вихід не дізнався.
    /// </summary>
    public ValueTask<Notice?> RemoveSessionAsync();
    public void SaveKey(ApiKey key);
}
