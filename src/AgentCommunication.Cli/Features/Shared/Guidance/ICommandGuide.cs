namespace AgentCommunication.Cli.Features.Shared.Guidance;

/// <summary>Готові рядки команд для агента: з повним шляхом до цієї програми й ідентифікатором його чату.</summary>
internal interface ICommandGuide
{
    public string BuildClaimLine(string sessionId);
    public string BuildCloseLine(string sessionId);
    public string BuildListLine(string sessionId);
    public string BuildReplyLine(string sessionId);
    public string BuildReplyLineTo(string sessionId, long messageId);
    public string BuildInboxLine(string sessionId);
    public string BuildImageLine(string sessionId, long messageId);
    public string BuildFileLine(string sessionId, long messageId);
    public string BuildOrchestratorLine(string sessionId);
}
