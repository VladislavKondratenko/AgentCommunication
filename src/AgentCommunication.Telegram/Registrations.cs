using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Feed;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Secrets;
using AgentCommunication.Telegram.Secrets.Keychain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Telegram;

public static class Registrations
{
    /// <summary>Межа з Telegram; потребує журналу, IGroupWhitelist, ISendQuota і налаштованого TelegramOptions.DataFolder.</summary>
    public static IServiceCollection AddTelegram(this IServiceCollection services)
    {
        services.AddOptions();
        services.TryAddSingleton(TimeProvider.System);

        AddSecrets(services);
        AddConnection(services);
        AddMessaging(services);
        return services;
    }

    private static void AddSecrets(IServiceCollection services)
    {
        services.AddSingleton<ISecretStore, FileSecretStore>();
        services.AddSingleton<ISavedLogin, SavedLogin>();
        services.AddSingleton<ILocalCipher, LocalCipher>();
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<ISecretCipher, DpapiSecretCipher>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            KeychainKeySource keySource = new(KeychainKeySource.DefaultAccountName);
            services.AddSingleton<IEncryptionKeySource>(keySource);
            services.AddSingleton<ISecretCipher, AesGcmSecretCipher>();
        }
        else
        {
            services.AddSingleton<ISecretCipher, UnsupportedSecretCipher>();
        }
    }

    private static void AddConnection(IServiceCollection services)
    {
        services.AddSingleton<ITelegramGatewayFactory, WTelegramGatewayFactory>();
        services.AddSingleton<IGatewayHolder, GatewayHolder>();
        services.AddSingleton<IStatusBoard, StatusBoard>();
        services.AddSingleton<ILoginPrompt, LoginPrompt>();
        services.AddSingleton<IConnectionSession, ConnectionSession>();
        services.AddSingleton<IConnectionRunner, ConnectionRunner>();
        services.AddSingleton<ILoginStorage, LoginStorage>();
        services.AddSingleton<ITelegramConnection, TelegramConnection>();
    }

    private static void AddMessaging(IServiceCollection services)
    {
        services.AddSingleton<IGroupDirectory, GroupDirectory>();
        services.AddSingleton<IGroupConverter, GroupConverter>();
        services.AddSingleton<IHistoryReader, HistoryReader>();
        services.AddSingleton<IDeliveryChecker, DeliveryChecker>();
        services.AddSingleton<IMessageSender, MessageSender>();
        services.AddSingleton<IGroupMessenger, GroupMessenger>();
        services.AddSingleton<IFeedPump, FeedPump>();
        services.AddSingleton<GroupFeed>();
        services.AddSingleton<IGroupFeed>(provider => provider.GetRequiredService<GroupFeed>());
        services.AddSingleton<IGroupEventPublisher>(provider => provider.GetRequiredService<GroupFeed>());
    }
}
