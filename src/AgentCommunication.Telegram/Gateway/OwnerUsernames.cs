using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Тримає чинними імена користувача власника: бібліотека читає їх лише під час входу, а за ними впізнають адресата (X57).
/// Окремих запитів не робить — бере з того, що Telegram надіслав сам.
/// </summary>
internal static class OwnerUsernames
{
    public static void AcceptUpdates(User owner, UpdatesBase updates)
    {
        AcceptPeers(owner, updates);
        foreach (UpdateUserName change in updates.UpdateList.OfType<UpdateUserName>().Where(x => x.user_id == owner.id))
        {
            // Перелік тут повний: окреме старе ім'я лишилося б чинним поруч із ним.
            owner.username = null;
            owner.usernames = change.usernames;
        }
    }

    public static void AcceptPeers(User owner, IPeerResolver peers)
    {
        PeerUser ownerPeer = new() { user_id = owner.id };
        // Скорочений запис імен не має: за ним усі вони зникли б.
        if (peers.UserOrChat(ownerPeer) is not User current || current.flags.HasFlag(User.Flags.min))
        {
            return;
        }

        owner.username = current.username;
        owner.usernames = current.usernames;
    }
}
