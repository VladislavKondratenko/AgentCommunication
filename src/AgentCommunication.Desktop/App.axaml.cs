using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shell;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop;

internal sealed partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly CancellationTokenSource _closing = new();

    public App(IServiceProvider services)
    {
        _services = services;
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            IHostMonitor monitor = _services.GetRequiredService<IHostMonitor>();
            desktop.MainWindow = new MainWindow { DataContext = _services.GetRequiredService<ShellViewModel>() };
            desktop.MainWindow.Opened += async (_, _) => await monitor.WatchAsync(_closing.Token);
            desktop.Exit += (_, _) => _closing.Cancel();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
