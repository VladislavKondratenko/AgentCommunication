namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>
/// Стежить, щоб вікно не працювало зі старим фоновим процесом: інсталятор і оновлення зупиняють його не на всіх системах.
/// </summary>
internal interface IHostVersionKeeper
{
    /// <summary>
    /// Перед заміною файлів: зупиняє процес і не дає чатам Claude Code підняти його знову. Кидає, лише якщо позначку
    /// оновлення не вдалося записати.
    /// </summary>
    public ValueTask StopForUpdateAsync(string version, CancellationToken cancellationToken);

    /// <summary>На старті вікна: оновлення позаду, тож процес іншої версії має завершитися; невдача нічого не зупиняє.</summary>
    public ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken);
}
