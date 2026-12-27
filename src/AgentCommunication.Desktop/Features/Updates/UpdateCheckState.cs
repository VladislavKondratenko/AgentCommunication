namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>Чим закінчилася перевірка оновлень, яку попросила людина.</summary>
internal enum UpdateCheckState
{
    None = 0,
    Checking = 1,
    Checked = 2,
    Failed = 3,
}
