using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;
using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Перетворення звичайної групи на супергрупу в межах одного з'єднання.</summary>
internal sealed class BasicGroupConversion
{
    private readonly Client _client;
    private readonly LibraryCallRunner _calls;

    public BasicGroupConversion(Client client, LibraryCallRunner calls)
    {
        _client = client;
        _calls = calls;
    }

    public async ValueTask<GroupSummary> ConvertAsync(long groupId, CancellationToken cancellationToken)
    {
        long chatId = GroupIdFormat.ParseBasicGroupId(groupId);
        UpdatesBase answer = await _calls.RunAsync(() => _client.Messages_MigrateChat(chatId), cancellationToken);
        InputChannelBase? link = GroupSummaryBuilder.FindConversionLink(answer.Chats.Values, chatId);
        GroupSummary? supergroup = link is null ? null : GroupSummaryBuilder.BuildLinked(answer.Chats.Values, link);

        // Запит прийнято, але супергрупи у відповіді немає: її долю з'ясує окреме читання.
        return supergroup ?? throw new GatewayException(GatewayFailure.Unavailable, NoticeCode.NoConnection);
    }

    // Не за списком діалогів: перетворена група може зникнути з нього разом із посиланням на супергрупу.
    public async ValueTask<GroupSummary?> FindConvertedAsync(long groupId, CancellationToken cancellationToken)
    {
        long chatId = GroupIdFormat.ParseBasicGroupId(groupId);
        Messages_Chats basicGroups = await _calls.RunAsync(() => _client.Messages_GetChats(chatId), cancellationToken);
        InputChannelBase? link = GroupSummaryBuilder.FindConversionLink(basicGroups.chats.Values, chatId);
        if (link is null)
        {
            return null;
        }

        Messages_Chats supergroups = await _calls.RunAsync(() => _client.Channels_GetChannels(link), cancellationToken);
        return GroupSummaryBuilder.BuildLinked(supergroups.chats.Values, link);
    }
}
