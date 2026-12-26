using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Tests.Mocks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests;

public sealed class RegistrationsTests
{
    [Fact(DisplayName = "AddTelegram складає всю межу; без ключа вона нікуди не з'єднується")]
    public async Task AddTelegram_WhenResolved()
    {
        using TemporaryFolder folder = new();
        ServiceCollection services = new();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(Substitute.For<IGroupWhitelist>());
        services.AddSingleton(Substitute.For<ISendQuota>());
        services.Configure<TelegramOptions>(options => options.DataFolder = folder.FolderPath);
        services.AddTelegram();
        await using ServiceProvider provider = services.BuildServiceProvider();

        ITelegramConnection connection = provider.GetRequiredService<ITelegramConnection>();
        await connection.ResumeAsync(CancellationToken.None);

        Assert.Equal(ConnectionState.NoKey, connection.Status.State);
        Assert.NotNull(provider.GetRequiredService<IGroupDirectory>());
        Assert.NotNull(provider.GetRequiredService<IGroupConverter>());
        Assert.NotNull(provider.GetRequiredService<IGroupMessenger>());
        Assert.NotNull(provider.GetRequiredService<IGroupFeed>());
        Assert.NotNull(provider.GetRequiredService<ILocalCipher>());
    }
}
