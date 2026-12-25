using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Agents;

/// <summary>Які чати слухають групу і які нещодавно зверталися: це бачить людина у вікні (X38).</summary>
internal interface IChatActivity
{
    public void AddSighting(AgentChat chat);
    public ProjectSummary FillChats(ProjectSummary project);
}
