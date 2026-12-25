using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class GroupSummaryBuilderTests
{
    private const long ChatId = 42;
    private const long SupergroupId = 77;
    private const string Title = "Bookstore";

    [Theory(DisplayName = "Перетвореної групи в списку немає, навіть якщо Telegram ще вважає її активною")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void IsActiveGroup_WhenBasicGroup(bool isConverted, bool expected)
    {
        Chat chat = BuildChat(isConverted);

        bool isActive = GroupSummaryBuilder.IsActiveGroup(chat);

        Assert.True(chat.IsActive);
        Assert.Equal(expected, isActive);
    }

    [Fact(DisplayName = "У відповіді на перетворення супергрупу знайдено за посиланням зі старої групи")]
    public void BuildLinked_WhenAnswerIsComplete()
    {
        const long expectedId = -1000000000077;
        Channel foreign = new() { id = SupergroupId + 1, title = "Warehouse", flags = Channel.Flags.megagroup };
        Channel supergroup = new() { id = SupergroupId, title = Title, flags = Channel.Flags.megagroup };
        ChatBase[] chats = [foreign, BuildChat(isConverted: true), supergroup];

        InputChannelBase? link = GroupSummaryBuilder.FindConversionLink(chats, ChatId);
        Assert.NotNull(link);
        GroupSummary? summary = GroupSummaryBuilder.BuildLinked(chats, link);

        Assert.Equal(expectedId, summary?.Id);
        Assert.Equal(Title, summary?.Title);
        Assert.True(summary?.IsSupergroup);
    }

    [Fact(DisplayName = "Групу не перетворено: посилання немає")]
    public void FindConversionLink_WhenGroupIsNotConverted()
    {
        ChatBase[] chats = [BuildChat(isConverted: false)];

        InputChannelBase? link = GroupSummaryBuilder.FindConversionLink(chats, ChatId);

        Assert.Null(link);
    }

    private static Chat BuildChat(bool isConverted)
    {
        InputChannel link = new(SupergroupId, access_hash: 1);
        return new() { id = ChatId, title = Title, migrated_to = isConverted ? link : null };
    }
}
