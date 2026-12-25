using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Зводить запит бібліотеки з відповіддю людини у вікні.</summary>
internal interface ILoginPrompt
{
    /// <summary>Блокує потік бібліотеки, доки людина не відповість або вхід не скасують.</summary>
    public string WaitForAnswer(LoginAnswerKind kind, CancellationToken cancellationToken);
    /// <summary>Повертає false, якщо такої відповіді зараз не чекають.</summary>
    public bool TryAcceptAnswer(LoginAnswer answer);
    /// <summary>Новий вхід: попередні питання більше не рахуються.</summary>
    public void Reset();
}
