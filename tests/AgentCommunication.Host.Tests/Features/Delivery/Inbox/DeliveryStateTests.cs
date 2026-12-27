using System.Text.Json;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class DeliveryStateTests : IDisposable
{
    private const string LettersKey = "Letters";

    private readonly HostSandbox _sandbox = new();

    [Fact(DisplayName = "Листи нових видів переживають перезапуск, але лежать окремо: старіша версія їх не розібрала б")]
    public async Task Save_WhenLetterKindIsNew()
    {
        InboxMessageKind[] kinds =
        [
            InboxMessageKind.Task,
            InboxMessageKind.PersonMessage,
            InboxMessageKind.ClaimNews,
            InboxMessageKind.OwnerReaction,
        ];
        Letter[] letters = [.. kinds.Select(BuildLetter).Select(x => x with { AssignedAt = DateTimeOffset.UnixEpoch })];
        await GetStore().UpdateAsync(state => state with { Letters = letters }, CancellationToken.None);

        _sandbox.ReopenServices();
        DeliveryState restored = GetStore().GetState();
        string json = await File.ReadAllTextAsync(GetPath());

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement familiar = document.RootElement.GetProperty(LettersKey);
        JsonElement orchestratorLetters = document.RootElement.GetProperty("OrchestratorLetters");
        string familiarText = familiar.GetRawText();
        Assert.Equal(letters, restored.Letters);
        Assert.Equal(1, familiar.GetArrayLength());
        Assert.Equal(2, orchestratorLetters.GetArrayLength());
        Assert.Contains(nameof(InboxMessageKind.Task), familiarText, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Реакція пишеться у файл лише тоді, коли вона є, і переживає перезапуск")]
    [InlineData(OwnerReaction.None, false)]
    [InlineData(OwnerReaction.No, true)]
    public async Task Save_WhenReactionIsGiven(OwnerReaction reaction, bool isWritten)
    {
        Letter draft = BuildLetter(InboxMessageKind.OwnerReaction);
        Letter letter = draft with { Content = draft.Content with { Reaction = reaction } };
        await GetStore().UpdateAsync(state => state with { Letters = [letter] }, CancellationToken.None);

        _sandbox.ReopenServices();
        DeliveryState restored = GetStore().GetState();
        string json = await File.ReadAllTextAsync(GetPath());

        bool hasReaction = json.Contains("\"Reaction\"", StringComparison.Ordinal);
        Assert.Equal([letter], restored.Letters);
        Assert.Equal(isWritten, hasReaction);
    }

    [Fact(DisplayName = "Файл бети 6 без нових полів читається: оркестратора й альбому немає, лист на місці")]
    public async Task Load_WhenFileIsOld()
    {
        const string json = """
            {
              "Positions": [{ "GroupId": -100, "LastMessageId": 7 }], "Chats": [],
              "Letters": [{
                "GroupId": -100, "SessionId": null,
                "Content": {
                  "Kind": "Task", "IsFromOwner": true,
                  "Message": {
                    "GroupId": -100, "Id": 7, "AuthorId": 1, "AuthorName": "Owner", "Text": "#task",
                    "SentAt": "2026-12-25T10:00:00+00:00", "EditedAt": null, "ReplyToId": null
                  }
                }
              }]
            }
            """;
        await File.WriteAllTextAsync(GetPath(), json);

        DeliveryState state = GetStore().GetState();

        Letter letter = Assert.Single(state.Letters);
        Assert.Equal(InboxMessageKind.Task, letter.Content.Kind);
        Assert.Null(letter.AssignedAt);
        Assert.Null(letter.Content.AlbumImageIds);
        Assert.Equal(OwnerReaction.None, letter.Content.Reaction);
        Assert.Empty(state.Orchestrators);
        Assert.Empty(state.TaskHolders);
        Assert.False(letter.HasUnreadTask);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private static Letter BuildLetter(InboxMessageKind kind)
    {
        GroupMessage message = new()
        {
            GroupId = FakeGroup.GroupId,
            Id = (long)kind,
            AuthorId = FakeGroup.OwnerId,
            AuthorName = "Owner",
            Text = "text",
            SentAt = DateTimeOffset.UnixEpoch,
        };
        InboxMessage content = new() { Kind = kind, Message = message, IsFromOwner = true };
        return new() { GroupId = FakeGroup.GroupId, Content = content };
    }

    private string GetPath()
    {
        return Path.Combine(_sandbox.DataFolder, DeliveryState.FileName);
    }

    private IStateStore<DeliveryState> GetStore()
    {
        return _sandbox.GetService<IStateStore<DeliveryState>>();
    }
}
