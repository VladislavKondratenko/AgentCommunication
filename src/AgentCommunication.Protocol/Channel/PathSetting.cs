using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Resources;

namespace AgentCommunication.Protocol.Channel;

internal static class PathSetting
{
    // Host працює в іншій теці, ніж клієнт: відносний шлях означав би для них різні місця.
    public static void EnsureFull(string path, string variable)
    {
        if (Path.IsPathFullyQualified(path) is false)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.FormatPathNotFull(variable));
        }
    }
}
