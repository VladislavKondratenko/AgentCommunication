namespace AgentCommunication.Host.Features.Delivery.Handover;

/// <summary>Повертає чати, збережені перед оновленням (X55).</summary>
internal interface IChatRestorer
{
    /// <summary>
    /// Викликати після замка єдиного екземпляра й до відкриття каналу. Не кидає винятків і чекає не довше кількох секунд;
    /// якщо система ще питає дозвіл на Keychain, чати додадуться у фоні, щойно людина дозволить.
    /// </summary>
    public ValueTask RestoreAsync(CancellationToken cancellationToken);
}
