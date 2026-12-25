namespace AgentCommunication.Domain.Messages;

/// <summary>Межа переписки агентів (X45).</summary>
public static class DialogLimits
{
    /// <summary>Відповіді одного чату в одній темі; остання — заключна. Сама заявка не рахується.</summary>
    public const int MaximumReplies = 5;
}
