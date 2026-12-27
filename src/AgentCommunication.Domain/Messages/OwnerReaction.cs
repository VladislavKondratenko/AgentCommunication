namespace AgentCommunication.Domain.Messages;

/// <summary>Чим власник відповів на запитання свого агента: реакцією на повідомлення замість тексту (X63).</summary>
public enum OwnerReaction
{
    /// <summary>Власник не відповів, або з його реакцій відповіді не зрозуміти.</summary>
    None = 0,
    /// <summary>👍</summary>
    Yes = 1,
    /// <summary>👎</summary>
    No = 2,
}
