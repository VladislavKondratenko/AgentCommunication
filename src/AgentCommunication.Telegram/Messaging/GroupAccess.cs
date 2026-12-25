using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Білий список — перша перевірка кожного читання й надсилання (A13).</summary>
internal static class GroupAccess
{
    public static void RequireAllowed(IGroupWhitelist whitelist, long groupId)
    {
        if (whitelist.IsAllowed(groupId) is false)
        {
            throw new DomainException(ErrorCode.GroupNotAllowed, Texts.GroupNotAllowed);
        }
    }
}
