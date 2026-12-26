using System.Security.Cryptography;
using System.Text;
using AgentCommunication.Domain;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Host.Features.Delivery;
using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Images;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Server;
using AgentCommunication.Protocol.Window;
using AgentCommunication.Telegram;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Handover;

/// <summary>Два процеси поспіль на одній теці даних; каналу не відкрито (T5).</summary>
public sealed class UpdateHandoverTests : IDisposable
{
    private const string NewVersion = "99.0.0";

    private static readonly DateTimeOffset Start = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);

    private readonly CancellationToken _token = CancellationToken.None;
    private readonly TemporaryFolder _folder = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly ReachableChat _chat = ReachableChatExample.Build("chat", Start);
    private readonly string _path;

    public UpdateHandoverTests()
    {
        _path = Path.Combine(_folder.Path, "chats.bin");
    }

    [Fact(DisplayName = "Після оновлення чат знову на зв'язку ще до відкриття каналу, а файл стерто")]
    public async Task StopOutdated_ThenRestore()
    {
        TimeSpan pause = TimeSpan.FromMinutes(1);
        await using (ServiceProvider old = BuildServices())
        {
            old.GetRequiredService<IReachableChats>().UpdateLink(_chat.Chat, _chat.Link);
            await old.GetRequiredService<IHostControl>().StopOutdatedAsync(NewVersion, _token);
        }

        bool wasWritten = File.Exists(_path);
        _time.Advance(pause);

        await using ServiceProvider updated = BuildServices();
        await updated.GetRequiredService<IChatRestorer>().RestoreAsync(_token);
        bool isLeft = File.Exists(_path);

        IReachableChats reachableChats = updated.GetRequiredService<IReachableChats>();
        ReachableChat restored = Assert.Single(reachableChats.GetAll());
        Assert.True(wasWritten);
        Assert.False(isLeft);
        Assert.Equal(_chat, restored);
    }

    [Fact(DisplayName = "Процес, що лише перевіряє замок і мову, файла не чіпає: він належить тому, хто відкриє канал")]
    public async Task Build_WhenOnlyLockIsResolved()
    {
        File.WriteAllText(_path, string.Empty);
        await using ServiceProvider services = BuildServices();

        services.GetRequiredService<ILanguagePreference>();
        services.GetRequiredService<IHostLock>();

        Assert.True(File.Exists(_path));
    }

    [Fact(DisplayName = "Звичайна зупинка файла не лишає")]
    public async Task Dispose_WhenChatIsOpen()
    {
        await using (ServiceProvider services = BuildServices())
        {
            services.GetRequiredService<IReachableChats>().UpdateLink(_chat.Chat, _chat.Link);
        }

        Assert.False(File.Exists(_path));
    }

    [Fact(DisplayName = "Файл записати не вдалося: процес однаково зупиняється")]
    public async Task StopOutdated_WhenWritingFails()
    {
        Directory.CreateDirectory(_path);
        await using ServiceProvider services = BuildServices();
        services.GetRequiredService<IReachableChats>().UpdateLink(_chat.Chat, _chat.Link);

        await services.GetRequiredService<IHostControl>().StopOutdatedAsync(NewVersion, _token);

        services.GetRequiredService<IHostApplicationLifetime>().Received().StopApplication();
        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [Fact(DisplayName = "Вікно від'єдналося, доки чати зберігалися: процес однаково зупиняється")]
    public async Task StopOutdated_WhenWindowDisconnects()
    {
        using ManualResetEventSlim entered = new();
        using ManualResetEventSlim release = new();
        using CancellationTokenSource disconnection = new();
        ILocalCipher cipher = Substitute.For<ILocalCipher>();
        cipher.Encode(Arg.Any<byte[]>()).Returns(_ =>
        {
            entered.Set();
            release.Wait();
            // Запис після кінця тесту завадив би стерти його теку.
            throw new CryptographicException();
        });
        await using ServiceProvider services = BuildServices(cipher);
        services.GetRequiredService<IReachableChats>().UpdateLink(_chat.Chat, _chat.Link);
        IHostControl control = services.GetRequiredService<IHostControl>();

        Task stopping = control.StopOutdatedAsync(NewVersion, disconnection.Token).AsTask();
        entered.Wait(_token);
        await disconnection.CancelAsync();
        await stopping;
        release.Set();

        services.GetRequiredService<IHostApplicationLifetime>().Received().StopApplication();
    }

    [WindowsFact(DisplayName = "Справжній шифр: чати повернулися тими самими, файла немає, а токена в ньому не було видно")]
    public async Task StopOutdated_WhenCipherIsReal()
    {
        await using ServiceProvider telegram = new ServiceCollection().AddTelegram().BuildServiceProvider();
        ILocalCipher cipher = telegram.GetRequiredService<ILocalCipher>();
        await using ServiceProvider old = BuildServices(cipher);
        old.GetRequiredService<IReachableChats>().UpdateLink(_chat.Chat, _chat.Link);
        await using ServiceProvider updated = BuildServices(cipher);

        await old.GetRequiredService<IHostControl>().StopOutdatedAsync(NewVersion, _token);
        string encoded = Encoding.Latin1.GetString(File.ReadAllBytes(_path));
        await updated.GetRequiredService<IChatRestorer>().RestoreAsync(_token);

        IReachableChats reachableChats = updated.GetRequiredService<IReachableChats>();
        ReachableChat restored = Assert.Single(reachableChats.GetAll());
        Assert.Equal(_chat, restored);
        Assert.Empty(Directory.GetFiles(_folder.Path));
        Assert.DoesNotContain(ReachableChatExample.Token, encoded, StringComparison.Ordinal);
        Assert.DoesNotContain(_chat.Link.Address, encoded, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private ServiceProvider BuildServices() => BuildServices(new FakeCipher());

    private ServiceProvider BuildServices(ILocalCipher cipher)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<ProjectStoreOptions>(options => options.DataFolder = _folder.Path);
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton(cipher);
        services.AddSingleton<ILanguagePreference>(new UkrainianPreference());
        services.AddSingleton(Substitute.For<ITelegramConnection>());
        services.AddSingleton(Substitute.For<IProjectRegistry>());
        services.AddSingleton(Substitute.For<IGroupMessenger>());
        services.AddSingleton(Substitute.For<IGroupFeed>());
        services.AddSingleton(Substitute.For<IWindowHost>());
        services.AddSingleton(Substitute.For<IHostApplicationLifetime>());
        services.AddSingleton<IHostControl, HostControl>();

        services.AddDomain().AddClaims().AddImages().AddDelivery().AddProtocolServer();
        return services.BuildServiceProvider(validateScopes: true);
    }
}
