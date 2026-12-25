using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Validators;

/// <summary>Перевірка параметрів пари до зміни; порушення — DomainException.</summary>
internal interface IProjectChangeValidator
{
    public void Validate(ProjectChange change);
}
