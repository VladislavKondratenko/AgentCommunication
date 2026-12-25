using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Login.Answers;

/// <summary>Готує введене до надсилання; null — це не схоже на номер, код чи пароль.</summary>
internal interface ILoginAnswerParser
{
    public LoginAnswer? Parse(LoginAnswerKind kind, string text);
}
