namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Правило заміни оркестратора (X44). Саме нічого не записує.</summary>
internal interface IOrchestratorAppointer
{
    /// <summary>
    /// Роль в іншого чату, досяжного або баченого за останню чверть години, без явної заміни — помилка OrchestratorTaken;
    /// новий чат того самого процесу після /clear бере її вільно. Той самий чат — той самий об'єкт стану.
    /// </summary>
    public DeliveryState SetOrchestrator(DeliveryState state, OrchestratorAppointment appointment);
}
