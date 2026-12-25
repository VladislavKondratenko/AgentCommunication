using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shell.Instances;
using AgentCommunication.Protocol;
using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Velopack;

namespace AgentCommunication.Desktop;

internal static class Program
{
    // STAThread вимагає Windows: без нього не працюють системні діалоги.
    [STAThread]
    private static int Main(string[] args)
    {
        // Перше: під час встановлення, оновлення й видалення інсталятор запускає вікно зі службовим аргументом, і програма
        // має завершитися тут, не зачепивши ні даних, ні фонового процесу.
        VelopackApp.Build().Run();

        ServiceCollection services = new();
        services.AddProtocolClient();
        services.AddDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();
        if (TryStartInstance(provider) is false)
        {
            return 0;
        }

        provider.GetRequiredService<ILanguageSwitcher>().Activate();

        return AppBuilder.Configure(() => new App(provider))
            .UsePlatformDetect()
            .WithInterFont()
            .StartWithClassicDesktopLifetime(args);
    }

    // Очікування блокує потік навмисно: async Main втратив би STAThread, а вікна й диспетчера ще немає.
    private static bool TryStartInstance(ServiceProvider provider)
    {
        IWindowInstance instance = provider.GetRequiredService<IWindowInstance>();
        return instance.TryStartAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult();
    }
}
