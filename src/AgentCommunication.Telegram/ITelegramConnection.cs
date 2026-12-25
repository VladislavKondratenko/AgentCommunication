using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram;

/// <summary>Вхід і стан з'єднання; тип бібліотеки MTProto назовні не виходить (A3).</summary>
public interface ITelegramConnection
{
    public ConnectionStatus Status { get; }
    public ValueTask ResumeAsync(CancellationToken cancellationToken);
    public ValueTask StartLoginAsync(ApiKey key, CancellationToken cancellationToken);
    public ValueTask ResetLoginAsync(CancellationToken cancellationToken);
    public ValueTask SubmitAnswerAsync(LoginAnswer answer, CancellationToken cancellationToken);
    public ValueTask CloseSessionAsync(CancellationToken cancellationToken);
}
