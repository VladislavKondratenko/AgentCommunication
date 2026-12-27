using System.Text.Json;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Resources;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Protocol.Server;

internal sealed class MethodTable : IMethodTable
{
    private readonly Dictionary<ProtocolMethod, Func<JsonElement?, CancellationToken, ValueTask<JsonElement?>>> _methods = [];

    public MethodTable(IAgentHost agentHost, IWindowHost windowHost, IHostControl hostControl)
    {
        AddAgentMethods(agentHost);
        AddWindowMethods(windowHost);
        AddAction<string>(ProtocolMethod.StopOutdated, hostControl.StopOutdatedAsync);
    }

    public ValueTask<JsonElement?> InvokeAsync(ChannelRequest request, CancellationToken cancellationToken)
    {
        bool isKnown = _methods.TryGetValue(
            request.Method,
            out Func<JsonElement?, CancellationToken, ValueTask<JsonElement?>>? method);
        if (isKnown is false || method is null)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.MethodUnknown);
        }

        return method(request.Payload, cancellationToken);
    }

    private void AddAgentMethods(IAgentHost host)
    {
        AddQuery<SubmitClaimRequest, SubmitClaimResult>(ProtocolMethod.SubmitClaim, host.SubmitClaimAsync);
        AddAction<CloseClaimRequest>(ProtocolMethod.CloseClaim, host.CloseClaimAsync);
        AddAction<ReplyRequest>(ProtocolMethod.SendReply, host.SendReplyAsync);
        AddQuery<AttachmentRequest, string>(ProtocolMethod.DownloadImage, host.DownloadImageAsync);
        AddQuery<AttachmentRequest, DownloadedFile>(ProtocolMethod.DownloadFile, host.DownloadFileAsync);
        AddAction<SendImageRequest>(ProtocolMethod.SendImage, host.SendImageAsync);
        AddAction<OrchestratorRequest>(ProtocolMethod.SetOrchestrator, host.SetOrchestratorAsync);
        AddQuery<AgentSession, IReadOnlyList<Claim>>(ProtocolMethod.GetActiveClaims, host.GetActiveClaimsAsync);
        AddQuery<AgentSession, IReadOnlyList<Claim>>(ProtocolMethod.GetOwnClaims, host.GetOwnClaimsAsync);
        AddQuery<AgentSession, IReadOnlyList<InboxMessage>>(ProtocolMethod.ReadNewMessages, host.ReadNewMessagesAsync);
    }

    private void AddWindowMethods(IWindowHost host)
    {
        AddQuery<ConnectionStatus>(ProtocolMethod.GetConnection, host.GetConnectionAsync);
        AddAction<ApiKey>(ProtocolMethod.StartLogin, host.StartLoginAsync);
        AddAction(ProtocolMethod.ResetLogin, host.ResetLoginAsync);
        AddAction<LoginAnswer>(ProtocolMethod.SubmitLoginAnswer, host.SubmitLoginAnswerAsync);
        AddAction(ProtocolMethod.CloseSession, host.CloseSessionAsync);
        AddQuery<IReadOnlyList<GroupSummary>>(ProtocolMethod.GetGroups, host.GetGroupsAsync);
        AddQuery<long, GroupSummary>(ProtocolMethod.ConvertGroup, host.ConvertGroupAsync);
        AddQuery<IReadOnlyList<ProjectSummary>>(ProtocolMethod.GetProjects, host.GetProjectsAsync);
        AddQuery<string, RepositoryInfo>(ProtocolMethod.GetRepository, host.GetRepositoryAsync);
        AddAction<NewProject>(ProtocolMethod.AddProject, host.AddProjectAsync);
        AddAction<ProjectChange>(ProtocolMethod.UpdateProject, host.UpdateProjectAsync);
        AddAction<string>(ProtocolMethod.AddExtraForToday, host.AddExtraForTodayAsync);
        AddAction<string>(ProtocolMethod.RemoveProject, host.RemoveProjectAsync);
        AddAction<bool>(ProtocolMethod.UpdatePauseForAll, host.UpdatePauseForAllAsync);
    }

    private void AddQuery<TResult>(ProtocolMethod method, Func<CancellationToken, ValueTask<TResult>> query)
    {
        _methods.Add(method, async (_, cancellationToken) =>
        {
            TResult result = await query(cancellationToken);
            return JsonSerializer.SerializeToElement(result, ChannelJson.Options);
        });
    }

    private void AddQuery<TRequest, TResult>(
        ProtocolMethod method,
        Func<TRequest, CancellationToken, ValueTask<TResult>> query)
    {
        _methods.Add(method, async (payload, cancellationToken) =>
        {
            TRequest request = ReadPayload<TRequest>(payload);
            TResult result = await query(request, cancellationToken);
            return JsonSerializer.SerializeToElement(result, ChannelJson.Options);
        });
    }

    private void AddAction(ProtocolMethod method, Func<CancellationToken, ValueTask> action)
    {
        _methods.Add(method, async (_, cancellationToken) =>
        {
            await action(cancellationToken);
            return null;
        });
    }

    private void AddAction<TRequest>(ProtocolMethod method, Func<TRequest, CancellationToken, ValueTask> action)
    {
        _methods.Add(method, async (payload, cancellationToken) =>
        {
            TRequest request = ReadPayload<TRequest>(payload);
            await action(request, cancellationToken);
            return null;
        });
    }

    private static TRequest ReadPayload<TRequest>(JsonElement? payload)
    {
        if (payload is null)
        {
            throw BuildInvalidPayloadError();
        }

        try
        {
            TRequest? request = payload.Value.Deserialize<TRequest>(ChannelJson.Options);
            return request ?? throw BuildInvalidPayloadError();
        }
        catch (JsonException)
        {
            throw BuildInvalidPayloadError();
        }
    }

    private static DomainException BuildInvalidPayloadError()
    {
        return new DomainException(ErrorCode.InvalidInput, Texts.RequestPayloadInvalid);
    }
}
