using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>З'єднання без Telegram (T5): хід входу задають делегати, сигнали — тест.</summary>
internal sealed class FakeGateway : ITelegramGateway
{
    private readonly Channel<GatewaySignal> _signals = Channel.CreateUnbounded<GatewaySignal>();

    public static TelegramAccount Account { get; } = new() { UserId = 501, Name = "Olena" };

    public Func<Action<string>, CancellationToken, Task<TelegramAccount>> QrLogin { get; init; } = WaitForeverAsync;
    public Func<string, CancellationToken, Task<TelegramAccount>> PhoneLogin { get; init; } = CompleteAsync;
    public Func<Task<TelegramAccount>> Resume { get; init; } = () => Task.FromResult(Account);
    public Func<CancellationToken, Task> Close { get; init; } = _ => Task.CompletedTask;
    public IReadOnlyList<long> SupergroupIds { get; init; } = [];
    public Queue<GroupChanges> Changes { get; init; } = [];
    public List<GroupPosition> RequestedPositions { get; } = [];
    public int StartPosition { get; init; }
    public GatewayException? ChangesFailure { get; init; }
    public int CloseCount { get; private set; }
    public long AccountId => Account.UserId;

    public void AddSignal(GatewaySignal signal)
    {
        _signals.Writer.TryWrite(signal);
    }

    public void Fail(GatewayException reason)
    {
        _signals.Writer.TryComplete(reason);
    }

    public async ValueTask<TelegramAccount> RequestQrLoginAsync(
        Action<string> publishUrl, CancellationToken cancellationToken) => await QrLogin(publishUrl, cancellationToken);
    public async ValueTask<TelegramAccount> RequestPhoneLoginAsync(string phone, CancellationToken cancellationToken) =>
        await PhoneLogin(phone, cancellationToken);
    public async ValueTask<TelegramAccount> ResumeLoginAsync(CancellationToken cancellationToken) => await Resume();

    public async ValueTask CloseSessionAsync(CancellationToken cancellationToken)
    {
        CloseCount++;
        await Close(cancellationToken);
    }

    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<GroupSummary?> FindConvertedGroupAsync(long groupId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<IReadOnlyList<long>> GetSupergroupIdsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(SupergroupIds);
    public ValueTask<HistoryPage> ReadHistoryPageAsync(HistoryPageQuery query, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<UploadedImage> UploadImageAsync(OutgoingImage image, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<GroupMessage> SendImageAsync(
        OutgoingMessage message, UploadedImage image, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<AttachmentContent> DownloadAttachmentAsync(
        AttachmentQuery query, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public ValueTask<GroupPosition> ReadPositionAsync(long groupId, CancellationToken cancellationToken)
    {
        GroupPosition position = new() { GroupId = groupId, Value = StartPosition };
        return ValueTask.FromResult(position);
    }

    public ValueTask<GroupChanges> ReadChangesAsync(GroupPosition position, CancellationToken cancellationToken)
    {
        RequestedPositions.Add(position);
        if (ChangesFailure is not null)
        {
            throw ChangesFailure;
        }

        GroupChanges nothing = new() { Events = [], Position = position.Value, IsFinal = true, IsTruncated = false };
        GroupChanges changes = Changes.Count > 0 ? Changes.Dequeue() : nothing;
        return ValueTask.FromResult(changes);
    }

    public async IAsyncEnumerable<GatewaySignal> ReadSignalsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (GatewaySignal signal in _signals.Reader.ReadAllAsync(cancellationToken))
        {
            yield return signal;
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public static async Task<TelegramAccount> WaitForeverAsync(Action<string> publishUrl, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return Account;
    }

    private static Task<TelegramAccount> CompleteAsync(string phone, CancellationToken cancellationToken) =>
        Task.FromResult(Account);
}
