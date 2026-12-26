using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Images.Send;

/// <summary>Підпис зображення: ті самі правила, що й для відповіді, а ще він не порожній і не схожий на задачу.</summary>
internal interface ICaptionBuilder
{
    /// <summary>Непридатний підпис — DomainException з InvalidInput.</summary>
    public StyledText BuildCaption(string caption);
}
