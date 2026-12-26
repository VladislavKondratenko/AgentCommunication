using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Protocol.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AgentCommunication.Host.Features.Connection.Startup;

/// <summary>
/// Життя єдиного екземпляра: замок, чати, канал, решта служб. Сам звільняє host, бо лише так замок переживе з'єднання з Telegram.
/// </summary>
internal static class HostRunner
{
    public static async Task RunAsync(IHost host)
    {
        IHostLock hostLock = host.Services.GetRequiredService<IHostLock>();
        using IDisposable? ownership = hostLock.TryAcquire();
        if (ownership is null)
        {
            return;
        }

        // Звільняється раніше за замок: інакше новий екземпляр відкрив би сесію, якої цей ще не закрив.
        using IHost owned = host;
        await RunServicesAsync(owned);
    }

    private static async Task RunServicesAsync(IHost host)
    {
        IProtocolServer server = host.Services.GetRequiredService<IProtocolServer>();
        IChatRestorer chatRestorer = host.Services.GetRequiredService<IChatRestorer>();
        IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

        // До каналу: перший же запит має бачити чати, які були відкриті перед оновленням (X55).
        await chatRestorer.RestoreAsync(lifetime.ApplicationStopping);

        // Канал, що не піднявся, не повинен запускати служб: достукатися до них було б нічим.
        Task serving = server.RunAsync(lifetime.ApplicationStopping).AsTask();
        if (serving.IsCompleted)
        {
            await serving;
            return;
        }

        Task stopping = StopAfterAsync(serving, lifetime);
        try
        {
            await host.StartAsync();
            await host.WaitForShutdownAsync();
        }
        finally
        {
            lifetime.StopApplication();
            await stopping;
        }
    }

    // Без каналу процес лише тримав би сесію й не давав піднятися справному екземпляру.
    private static async Task StopAfterAsync(Task serving, IHostApplicationLifetime lifetime)
    {
        try
        {
            await serving;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }
}
