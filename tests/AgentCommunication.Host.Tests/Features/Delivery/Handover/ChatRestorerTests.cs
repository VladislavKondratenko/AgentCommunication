using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Handover;

/// <summary>Шифр чекає на «дозвіл», як Keychain на macOS; сховище справжнє, файл — дублер.</summary>
public sealed class ChatRestorerTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RealLimit = TimeSpan.FromSeconds(30);

    private readonly CancellationToken _token = CancellationToken.None;
    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeCipher _realCipher = new();
    private readonly ILocalCipher _cipher = Substitute.For<ILocalCipher>();
    private readonly IChatHandoverFile _file = Substitute.For<IChatHandoverFile>();
    private readonly ManualResetEventSlim _entered = new();
    private readonly ManualResetEventSlim _permission = new();
    private readonly ReachableChat _chat = ReachableChatExample.Build("chat", Start);
    private readonly ReachableChats _reachableChats;
    private readonly ChatHandoverStore _store;
    private readonly ChatRestorer _restorer;

    public ChatRestorerTests()
    {
        _cipher.Encode(Arg.Any<byte[]>()).Returns(call => _realCipher.Encode(call.Arg<byte[]>()));
        _cipher.Decode(Arg.Any<byte[]>()).Returns(call => DecodeAfterPermission(call.Arg<byte[]>()));
        _reachableChats = new(_time);
        _store = new(_file, _cipher, _time, NullLogger<ChatHandoverStore>.Instance);
        _restorer = BuildRestorer(_store);
    }

    [Fact(DisplayName = "Дозвіл дано після старту: чати додано у фоні")]
    public async Task Restore_WhenPermissionIsLate()
    {
        await StartWithoutPermissionAsync();
        int countBefore = _reachableChats.GetAll().Count;
        Task change = _reachableChats.GetNextChange();

        _permission.Set();
        await change.WaitAsync(RealLimit);

        ReachableChat restored = Assert.Single(_reachableChats.GetAll());
        Assert.Equal(0, countBefore);
        Assert.Equal(_chat, restored);
    }

    [Fact(DisplayName = "Дозвіл дано за понад десять хвилин: чатів не повертаємо")]
    public async Task Restore_WhenPermissionIsTooLate()
    {
        TimeSpan lifetime = TimeSpan.FromMinutes(10);
        await StartWithoutPermissionAsync();
        Task change = _reachableChats.GetNextChange();
        _time.Advance(lifetime);

        _permission.Set();
        await change.WaitAsync(RealLimit);

        Assert.Empty(_reachableChats.GetAll());
    }

    [Fact(DisplayName = "Доки чекали дозволу, чат звернувся сам: його новий канал лишається")]
    public async Task Restore_WhenChatCameFirst()
    {
        await StartWithoutPermissionAsync();
        ReachableChat fresh = ReachableChatExample.Build("fresh", Start);
        _reachableChats.UpdateLink(_chat.Chat, fresh.Link);
        Task change = _reachableChats.GetNextChange();

        _permission.Set();
        await change.WaitAsync(RealLimit);

        ReachableChat remaining = Assert.Single(_reachableChats.GetAll());
        Assert.Equal(fresh.Link, remaining.Link);
    }

    [Fact(DisplayName = "Файл читається надто довго: старт так само не чекає")]
    public async Task Restore_WhenFileHangs()
    {
        TaskCompletionSource<byte[]?> reading = new();
        ValueTask<byte[]?> readingTask = new(reading.Task);
        _file.ReadOnceAsync(Arg.Any<CancellationToken>()).Returns(readingTask);

        Task restoring = _restorer.RestoreAsync(_token).AsTask();
        await AdvanceUntilCompletedAsync(restoring);

        Assert.False(reading.Task.IsCompleted);
        Assert.Empty(_reachableChats.GetAll());
    }

    [Fact(DisplayName = "Процес зупиняється, доки система питає дозвіл: на читання не чекаємо")]
    public async Task Restore_WhenStopping()
    {
        using CancellationTokenSource stopping = new();
        await SaveChatAsync();

        Task restoring = _restorer.RestoreAsync(stopping.Token).AsTask();
        _entered.Wait(_token);
        await stopping.CancelAsync();
        await restoring.WaitAsync(RealLimit);

        Assert.Empty(_reachableChats.GetAll());
    }

    [Fact(DisplayName = "Несподіваний збій сховища старту не зриває")]
    public async Task Restore_WhenStoreFails()
    {
        IChatHandoverStore store = Substitute.For<IChatHandoverStore>();
        ValueTask<IReadOnlyList<ReachableChat>> failure =
            ValueTask.FromException<IReadOnlyList<ReachableChat>>(new InvalidOperationException());
        store.LoadOnceAsync(Arg.Any<CancellationToken>()).Returns(failure);

        await BuildRestorer(store).RestoreAsync(_token);

        Assert.Empty(_reachableChats.GetAll());
    }

    // Подій не звільняємо: фоновий потік ще може на них чекати, а пам'ять прибере збирач сміття.
    public void Dispose()
    {
        _permission.Set();
    }

    private ChatRestorer BuildRestorer(IChatHandoverStore store)
    {
        return new(store, _reachableChats, _time, NullLogger<ChatRestorer>.Instance);
    }

    private byte[] DecodeAfterPermission(byte[] encoded)
    {
        _entered.Set();
        _permission.Wait();
        return _realCipher.Decode(encoded);
    }

    private async ValueTask StartWithoutPermissionAsync()
    {
        await SaveChatAsync();
        Task restoring = _restorer.RestoreAsync(_token).AsTask();
        _entered.Wait(_token);
        await AdvanceUntilCompletedAsync(restoring);
    }

    private async ValueTask SaveChatAsync()
    {
        byte[]? encoded = null;
        _file.WriteAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            encoded = call.Arg<byte[]>();
            return ValueTask.CompletedTask;
        });
        await _store.SaveAsync([_chat], _token);
        ValueTask<byte[]?> reading = new(encoded);
        _file.ReadOnceAsync(Arg.Any<CancellationToken>()).Returns(reading);
    }

    // Таймер очікування може з'явитися трохи пізніше за виклик шифру, тож час зсуваємо, доки він спрацює.
    private async ValueTask AdvanceUntilCompletedAsync(Task work)
    {
        while (work.IsCompleted is false)
        {
            _time.Advance(WaitLimit);
            await Task.Yield();
        }

        await work;
    }
}
