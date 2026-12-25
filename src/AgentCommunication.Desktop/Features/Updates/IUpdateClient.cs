namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>Релізи утиліти на GitHub і встановлення новішого (X42).</summary>
internal interface IUpdateClient
{
    /// <summary>Null — новішої версії немає або програму запущено не зі встановленої копії.</summary>
    public ValueTask<string?> FindNewVersionAsync(CancellationToken cancellationToken);

    /// <summary>Скачує знайдену версію; поступ — у відсотках.</summary>
    public ValueTask LoadUpdateAsync(IProgress<int> progress, CancellationToken cancellationToken);

    /// <summary>Завершує програму, замінює її скачаною версією й відкриває знову.</summary>
    public void ApplyAndRestart();
}
