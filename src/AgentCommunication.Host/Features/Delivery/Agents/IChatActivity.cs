using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

/// <summary>Які чати групи досяжні й які нещодавно зверталися: це бачить людина у вікні (X38, X43).</summary>
internal interface IChatActivity
{
    /// <summary>Чат звернувся. Канал оновлюється з кожним зверненням: без нього чат перестає бути досяжним.</summary>
    public void AddSighting(AgentChat chat, SessionLink? link);
    /// <summary>Додає до проєкту його чати й те, чи є серед них оркестратор (X44).</summary>
    public ProjectSummary FillChats(ProjectSummary project);
}
