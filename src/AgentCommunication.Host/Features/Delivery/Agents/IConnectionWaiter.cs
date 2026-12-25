namespace AgentCommunication.Host.Features.Delivery.Agents;

/// <summary>Одразу після запуску з'єднання ще піднімається, і дія агента чекає на нього, а не падає.</summary>
internal interface IConnectionWaiter
{
    /// <summary>Недовго чекає з'єднання; не дочекалися або входу немає — NotConnected.</summary>
    public ValueTask WaitConnectionAsync(CancellationToken cancellationToken);
}
