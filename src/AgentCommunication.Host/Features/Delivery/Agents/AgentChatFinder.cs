using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class AgentChatFinder : IAgentChatFinder
{
    private readonly IProjectRegistry _projects;

    public AgentChatFinder(IProjectRegistry projects)
    {
        _projects = projects;
    }

    public async ValueTask<AgentChat> GetChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat? chat = await FindChatAsync(session, cancellationToken);
        if (chat is null)
        {
            string message = Texts.Format(Texts.Delivery_ProjectNotFound, session.Folder);
            throw new DomainException(ErrorCode.ProjectNotFound, message);
        }

        return chat;
    }

    public async ValueTask<AgentChat?> FindChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        ProjectSummary? project = await _projects.FindByFolderAsync(session.Folder, cancellationToken);
        return project is null ? null : new() { SessionId = session.SessionId, GroupId = project.GroupId };
    }
}
