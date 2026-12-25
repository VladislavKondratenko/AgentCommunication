using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Claims.Submit;

/// <summary>Показує номер надісланої заявки й перетини; рішення лишає агентові (X29).</summary>
internal interface ISubmitResultFormatter
{
    public string FormatResult(SubmitClaimResult result, string sessionId);
}
