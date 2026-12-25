namespace AgentCommunication.Telegram.Notices;

/// <summary>
/// Причина для людини без тексту: фоновий цикл не знає мови вікна, тож текст будується там, де його читають (X27).
/// </summary>
internal sealed record class Notice
{
    public required NoticeCode Code { get; init; }
    public string? Detail { get; init; }
}
