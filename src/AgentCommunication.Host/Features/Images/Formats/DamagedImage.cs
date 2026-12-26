using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Спільна відмова для всіх форматів: пошкоджене зображення в групу не йде.</summary>
internal static class DamagedImage
{
    public static DomainException BuildException()
    {
        return new(ErrorCode.InvalidInput, Texts.Images_Damaged);
    }
}
