using System.Text;
using AgentCommunication.Host.Features.Connection.Startup;
using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Handover;

/// <summary>Справжні файли й журнал; шифр — дублер.</summary>
public sealed class ChatHandoverStoreTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(3);

    private readonly CancellationToken _token = CancellationToken.None;
    private readonly TemporaryFolder _folder = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeCipher _cipher = new();
    private readonly LoggerFactory _loggerFactory = new();
    private readonly IReadOnlyList<ReachableChat> _chats;
    private readonly ChatHandoverFile _file;
    private readonly ChatHandoverStore _store;
    private readonly string _path;

    public ChatHandoverStoreTests()
    {
        DateTimeOffset seenAt = Start.AddMinutes(-1);
        _chats = [ReachableChatExample.Build("first", seenAt), ReachableChatExample.Build("second", Start)];

        ProjectStoreOptions options = new() { DataFolder = _folder.Path };
        LogFile logFile = new(_folder.Path);
        _loggerFactory.AddProvider(new FileLoggerProvider(logFile, _time));

        _file = new(Options.Create(options), _time);
        _store = BuildStore(_cipher);
        _path = Path.Combine(_folder.Path, "chats.bin");
    }

    [Fact(DisplayName = "Чати повертаються один раз, а токена й адреси немає ні у файлі, ні в журналі")]
    public async Task LoadOnce_WhenSaved()
    {
        await _store.SaveAsync(_chats, _token);
        string encoded = Encoding.Latin1.GetString(File.ReadAllBytes(_path));

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);
        IReadOnlyList<ReachableChat> repeated = await _store.LoadOnceAsync(_token);

        string address = _chats[0].Link.Address;
        string log = ReadLog();
        Assert.Equal(_chats, loaded);
        Assert.Empty(repeated);
        Assert.False(File.Exists(_path));
        Assert.DoesNotContain(ReachableChatExample.Token, encoded, StringComparison.Ordinal);
        Assert.DoesNotContain(address, encoded, StringComparison.Ordinal);
        Assert.DoesNotContain(ReachableChatExample.Token, log, StringComparison.Ordinal);
        Assert.DoesNotContain(address, log, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Файл стерто ще до розшифрування")]
    public async Task LoadOnce_DeletesFileBeforeDecoding()
    {
        await _store.SaveAsync(_chats, _token);
        bool? wasPresent = null;
        ILocalCipher cipher = Substitute.For<ILocalCipher>();
        cipher.Decode(Arg.Any<byte[]>()).Returns(call =>
        {
            wasPresent = File.Exists(_path);
            return _cipher.Decode(call.Arg<byte[]>());
        });

        IReadOnlyList<ReachableChat> loaded = await BuildStore(cipher).LoadOnceAsync(_token);

        Assert.Equal(_chats, loaded);
        Assert.False(wasPresent);
    }

    [Theory(DisplayName = "Десять хвилин — ще приймаємо, старіше — ні, а файл стерто завжди")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task LoadOnce_WhenTimePasses(int extraSeconds, bool isAccepted)
    {
        int expectedCount = isAccepted ? _chats.Count : 0;
        TimeSpan extra = TimeSpan.FromSeconds(extraSeconds);
        await _store.SaveAsync(_chats, _token);
        _time.Advance(Lifetime + extra);

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);

        Assert.Equal(expectedCount, loaded.Count);
        Assert.False(File.Exists(_path));
    }

    [Fact(DisplayName = "Час запису з майбутнього не приймаємо")]
    public async Task LoadOnce_WhenWrittenInFuture()
    {
        DateTimeOffset future = Start.AddSeconds(1);
        await WriteEncodedAsync($$"""{"WrittenAt":"{{future:O}}","Chats":[]}""");

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);

        string log = ReadLog();
        Assert.Empty(loaded);
        Assert.False(File.Exists(_path));
        Assert.Contains("застаріли", log, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Розшифроване, але чуже за змістом не приймаємо й не журналюємо")]
    [InlineData("session-token-secret")]
    [InlineData("null")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00"}""")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00","Chats":[{"Chat":null}]}""")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00","Chats":[null]}""")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00","Chats":[{"Chat":{"SessionId":"","GroupId":1},"Link":{"Address":"a","Token":"t"},"LastSeenAt":"2026-12-26T10:00:00+00:00"}]}""")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00","Chats":[{"Chat":{"SessionId":"s","GroupId":1},"Link":{"Address":"","Token":"t"},"LastSeenAt":"2026-12-26T10:00:00+00:00"}]}""")]
    [InlineData("""{"WrittenAt":"2026-12-26T10:00:00+00:00","Chats":[{"Chat":{"SessionId":"s","GroupId":1},"Link":{"Address":"a","Token":" "},"LastSeenAt":"2026-12-26T10:00:00+00:00"}]}""")]
    public async Task LoadOnce_WhenContentIsForeign(string content)
    {
        await WriteEncodedAsync(content);

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);

        string log = ReadLog();
        Assert.Empty(loaded);
        Assert.False(File.Exists(_path));
        Assert.Contains("JsonException", log, StringComparison.Ordinal);
        Assert.DoesNotContain(ReachableChatExample.Token, log, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Файл, який не розшифрувати, стерто й не прийнято")]
    [InlineData("")]
    [InlineData("plain text")]
    public async Task LoadOnce_WhenFileIsDamaged(string content)
    {
        File.WriteAllText(_path, content);

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);

        string log = ReadLog();
        Assert.Empty(loaded);
        Assert.False(File.Exists(_path));
        Assert.Contains("CryptographicException", log, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Файл не вдалося стерти: вміст не розшифровуємо")]
    public async Task LoadOnce_WhenDeletionFails()
    {
        IChatHandoverFile file = Substitute.For<IChatHandoverFile>();
        ILocalCipher cipher = Substitute.For<ILocalCipher>();
        ValueTask<byte[]?> failure = ValueTask.FromException<byte[]?>(new IOException());
        file.ReadOnceAsync(_token).Returns(failure);
        ChatHandoverStore store = new(file, cipher, _time, _loggerFactory.CreateLogger<ChatHandoverStore>());

        IReadOnlyList<ReachableChat> loaded = await store.LoadOnceAsync(_token);

        string log = ReadLog();
        Assert.Empty(loaded);
        Assert.Contains(nameof(IOException), log, StringComparison.Ordinal);
        cipher.DidNotReceiveWithAnyArgs().Decode([]);
    }

    [Fact(DisplayName = "Чатів немає — файла немає")]
    public async Task Save_WhenListIsEmpty()
    {
        await _store.SaveAsync([], _token);

        Assert.False(File.Exists(_path));
    }

    [Fact(DisplayName = "Чатів уже немає: файл попереднього оновлення стерто")]
    public async Task Save_WhenListBecomesEmpty()
    {
        await _store.SaveAsync(_chats, _token);

        await _store.SaveAsync([], _token);

        Assert.False(File.Exists(_path));
    }

    [Fact(DisplayName = "Одночасні повторні записи лишають один цілий файл")]
    public async Task Save_WhenRepeated()
    {
        const int saveCount = 8;
        Task[] saves = [.. Enumerable.Range(0, saveCount).Select(_ => _store.SaveAsync(_chats, _token).AsTask())];

        await Task.WhenAll(saves);

        IReadOnlyList<ReachableChat> loaded = await _store.LoadOnceAsync(_token);
        Assert.Equal(_chats, loaded);
    }

    [Fact(DisplayName = "Збій шифрування: файла немає, у журналі лише тип винятку")]
    public async Task Save_WhenCipherFails()
    {
        InvalidOperationException failure = new(ReachableChatExample.Token);
        ILocalCipher cipher = Substitute.For<ILocalCipher>();
        cipher.Encode(Arg.Any<byte[]>()).Throws(failure);

        await BuildStore(cipher).SaveAsync(_chats, _token);

        string log = ReadLog();
        Assert.False(File.Exists(_path));
        Assert.Contains(nameof(InvalidOperationException), log, StringComparison.Ordinal);
        Assert.DoesNotContain(ReachableChatExample.Token, log, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Шифр завис: збереження чекає не довше кількох секунд")]
    public async Task Save_WhenCipherHangs()
    {
        using ManualResetEventSlim entered = new();
        using ManualResetEventSlim release = new();
        ILocalCipher cipher = Substitute.For<ILocalCipher>();
        cipher.Encode(Arg.Any<byte[]>()).Returns(_ => WaitRelease(entered, release));
        // Журнал у пам'яті: фоновий потік допише його вже після тесту, а відкритий файл завадив би стерти теку.
        LogRecorder log = new();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(log));
        ChatHandoverStore store = new(_file, cipher, _time, loggerFactory.CreateLogger<ChatHandoverStore>());

        Task saving = store.SaveAsync(_chats, _token).AsTask();
        entered.Wait(_token);
        await AdvanceUntilCompletedAsync(saving);
        IReadOnlyList<LogLevel> levels = log.Levels;
        release.Set();

        Assert.Equal([LogLevel.Warning], levels);
    }

    public void Dispose()
    {
        _loggerFactory.Dispose();
        _folder.Dispose();
    }

    private static byte[] WaitRelease(ManualResetEventSlim entered, ManualResetEventSlim release)
    {
        entered.Set();
        release.Wait();
        throw new InvalidOperationException();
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

    private ChatHandoverStore BuildStore(ILocalCipher cipher)
    {
        return new(_file, cipher, _time, _loggerFactory.CreateLogger<ChatHandoverStore>());
    }

    private async ValueTask WriteEncodedAsync(string content)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        byte[] encoded = _cipher.Encode(bytes);
        await _file.WriteAsync(encoded, _token);
    }

    private string ReadLog()
    {
        return File.ReadAllText(Path.Combine(_folder.Path, "host.log"));
    }
}
