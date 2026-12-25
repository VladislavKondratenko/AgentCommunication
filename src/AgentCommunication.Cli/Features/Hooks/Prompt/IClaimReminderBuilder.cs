namespace AgentCommunication.Cli.Features.Hooks.Prompt;

/// <summary>Пропозиція в один рядок для чату без заявки; робота від неї не залежить (X29).</summary>
internal interface IClaimReminderBuilder
{
    public string BuildReminder(string sessionId);
}
