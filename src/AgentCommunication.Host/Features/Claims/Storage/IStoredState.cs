namespace AgentCommunication.Host.Features.Claims.Storage;

/// <summary>Стан, що переживає перезапуск; кожен вид стану має власний файл у теці даних (A4).</summary>
internal interface IStoredState
{
    public static abstract string FileName { get; }
}
