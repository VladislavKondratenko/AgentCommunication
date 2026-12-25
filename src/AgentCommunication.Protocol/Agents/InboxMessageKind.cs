namespace AgentCommunication.Protocol.Agents;

/// <summary>Чому повідомлення адресовано саме цьому чату.</summary>
public enum InboxMessageKind
{
    None = 0,
    ReplyToClaim = 1,
    Task = 2,
    OverlappingClaim = 3,
    ReplyToMessage = 4,
}
