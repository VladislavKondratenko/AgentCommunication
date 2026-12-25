using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Client;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Server;
using AgentCommunication.Protocol.Updates;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Protocol;

public static class Registrations
{
    /// <summary>IAgentHost, IWindowHost та IHostControl через канал, ILanguagePreference, IUpdateMark та IVersionNews; фоновий процес піднімається за першої потреби.</summary>
    public static IServiceCollection AddProtocolClient(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => BuildChannelOptions());
        services.TryAddSingleton<ILanguagePreference, LanguagePreference>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IUpdateMark, UpdateMark>();
        services.AddSingleton<IVersionNews, VersionNews>();
        services.AddSingleton<IHostLauncher, HostLauncher>();
        services.AddSingleton<IChannelConnector, ChannelConnector>();
        services.AddSingleton<IChannelClient, ChannelClient>();
        services.AddSingleton<IAgentHost, AgentHostClient>();
        services.AddSingleton<IWindowHost, WindowHostClient>();
        services.AddSingleton<IHostControl, HostControlClient>();

        return services;
    }

    /// <summary>IHostLock, IProtocolServer, ILanguagePreference; потребує в контейнері IAgentHost, IWindowHost, IHostControl і журналу.</summary>
    public static IServiceCollection AddProtocolServer(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => BuildChannelOptions());
        services.TryAddSingleton<ILanguagePreference, LanguagePreference>();
        services.AddSingleton<IHostLock, HostLock>();
        services.AddSingleton<IListenerFactory, ListenerFactory>();
        services.AddSingleton<IMethodTable, MethodTable>();
        services.AddSingleton<IRequestDispatcher, RequestDispatcher>();
        services.AddSingleton<IConnectionHandler, ConnectionHandler>();
        services.AddSingleton<IProtocolServer, ProtocolServer>();

        return services;
    }

    private static ChannelOptions BuildChannelOptions()
    {
        string? dataFolder = Environment.GetEnvironmentVariable(DataFolder.OverrideVariable);
        string? hostPath = Environment.GetEnvironmentVariable(ChannelOptionsBuilder.HostPathVariable);

        return ChannelOptionsBuilder.Build(dataFolder, hostPath);
    }
}
