using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Дії, доступні агентові. Лімітів, паузи й білого списку тут немає навмисно (A10).</summary>
public interface IAgentHost
{
    public ValueTask<SubmitClaimResult> SubmitClaimAsync(SubmitClaimRequest request, CancellationToken cancellationToken);
    public ValueTask CloseClaimAsync(CloseClaimRequest request, CancellationToken cancellationToken);
    public ValueTask SendReplyAsync(ReplyRequest request, CancellationToken cancellationToken);
    /// <summary>Повертає повний шлях до тимчасового файла: згодом його буде стерто (X52).</summary>
    public ValueTask<string> DownloadImageAsync(AttachmentRequest request, CancellationToken cancellationToken);
    /// <summary>Те саме для файла (X59); зображення цим методом не завантажується, і навпаки.</summary>
    public ValueTask<string> DownloadFileAsync(AttachmentRequest request, CancellationToken cancellationToken);
    public ValueTask SendImageAsync(SendImageRequest request, CancellationToken cancellationToken);
    public ValueTask SetOrchestratorAsync(OrchestratorRequest request, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<InboxMessage>> ReadNewMessagesAsync(AgentSession session, CancellationToken cancellationToken);
}
