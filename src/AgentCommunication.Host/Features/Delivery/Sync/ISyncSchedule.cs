namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>Які групи наздогнали історію, які ні й коли повторити спробу; у кожної групи пауза своя.</summary>
internal interface ISyncSchedule
{
    /// <summary>Номер скидання: прочитане до нього вже не означає, що група наздогнала.</summary>
    public long Version { get; }

    /// <summary>Розрив або інший акаунт скидають усі групи разом із паузами: прочитане стосувалося попереднього з'єднання.</summary>
    public void CheckConnection();
    public bool IsSynced(long groupId);

    /// <summary>З'єднання є, група відстала, і пауза після збою минула.</summary>
    public bool IsDue(long groupId);
    public bool IsFailing(long groupId);
    public void SetSynced(long groupId, long version);
    public void SetFailed(long groupId);
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);

    /// <summary>Усі групи доведеться перечитати; паузи після збоїв лишаються.</summary>
    public void Reset();
}
