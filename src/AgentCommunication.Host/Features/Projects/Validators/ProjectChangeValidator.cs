using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Validators;

internal sealed class ProjectChangeValidator : IProjectChangeValidator
{
    private const int MinimumDailyLimit = 1;

    public void Validate(ProjectChange change)
    {
        if (change.DailyLimit < MinimumDailyLimit)
        {
            string message = Texts.Format(Texts.DailyLimitTooSmall, MinimumDailyLimit);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }
}
