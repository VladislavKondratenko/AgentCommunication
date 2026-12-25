namespace AgentCommunication.Desktop.Features.Login;

/// <summary>
/// Пам'ятає екран входу, який відкрила людина: номер замість QR-коду, заміну ключа чи новий вхід після виходу.
/// Фоновий процес про це не знає, доки не отримає введене.
/// </summary>
internal interface ILoginEntrySelector
{
    public event EventHandler? Changed;
    public LoginEntry Entry { get; }
    public void Select(LoginEntry entry);
    public void Reset();
}
