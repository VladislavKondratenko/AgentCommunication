using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Claims.History;

/// <summary>Порівняння редакцій одного повідомлення.</summary>
internal static class MessageVersion
{
    /// <summary>Подія могла чекати в черзі довше, ніж тривало читання історії, тож новішу редакцію вона не замінює.</summary>
    public static bool IsOutdated(GroupMessage candidate, GroupMessage known)
    {
        return known.EditedAt is DateTimeOffset knownEdit
            && (candidate.EditedAt is null || candidate.EditedAt < knownEdit);
    }
}
