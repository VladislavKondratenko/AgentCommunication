namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>
/// Стежить, щоб вікно не працювало зі старим фоновим процесом: інсталятор і оновлення зупиняють його не на всіх системах.
/// </summary>
internal interface IHostVersionKeeper
{
    /// <summary>Просить процес іншої версії завершитися; невдача нічого не зупиняє.</summary>
    public ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken);
}
