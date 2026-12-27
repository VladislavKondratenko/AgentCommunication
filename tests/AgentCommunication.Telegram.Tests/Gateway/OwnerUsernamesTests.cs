using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class OwnerUsernamesTests
{
    private const string NewUsername = "olena_new";

    [Fact(DisplayName = "Повний запис власника у відповіді Telegram замінює всі його відомі імена")]
    public void AcceptPeers_WhenOwnerIsFull()
    {
        User owner = OwnerSamples.BuildOwner();
        User current = new() { id = OwnerSamples.Id, username = NewUsername };

        OwnerUsernames.AcceptPeers(owner, BuildAnswer(current));

        Assert.Equal([NewUsername], owner.ActiveUsernames);
    }

    [Theory(DisplayName = "Скорочений запис власника і записи інших людей його імен не змінюють")]
    [InlineData(OwnerSamples.Id, User.Flags.min)]
    [InlineData(OwnerSamples.Id + 1, User.Flags.has_username)]
    public void AcceptPeers_WhenUserIsUnsuitable(long userId, User.Flags flags)
    {
        User owner = OwnerSamples.BuildOwner();
        User other = new() { id = userId, username = NewUsername, flags = flags };

        OwnerUsernames.AcceptPeers(owner, BuildAnswer(other));

        Assert.Equal([OwnerSamples.MainUsername, OwnerSamples.SecondUsername], owner.ActiveUsernames);
    }

    private static Messages_ChannelMessages BuildAnswer(User user)
    {
        Messages_ChannelMessages answer = MediaSamples.BuildAnswer();
        answer.users[user.id] = user;
        return answer;
    }
}
