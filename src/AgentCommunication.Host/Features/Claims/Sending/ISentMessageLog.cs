namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Який чат що надіслав. Відсутній запис означає, що чат невідомий.</summary>
internal interface ISentMessageLog
{
    /// <summary>Пошкоджений файл — помилка тут, до мережі: інакше надіслане лишилося б без автора.</summary>
    public void CheckState();
    public SentMessage? FindMessage(long groupId, long messageId);
    public IReadOnlyList<SentMessage> FindClaims(long groupId);
    public IReadOnlySet<long> FindClaimIds(AgentChat chat);
    /// <summary>Відповіді чату без заключних підтверджень: у них власна межа (X60).</summary>
    public IReadOnlySet<long> FindReplyIds(AgentChat chat);
    public IReadOnlySet<long> FindAgreementIds(AgentChat chat);

    /// <summary>Збій запису на диск — виняток, але зв'язок уже діє в пам'яті й збережеться з наступним записом.</summary>
    public ValueTask AddAsync(SentMessage message, CancellationToken cancellationToken);
}
