using Avalonia;
using Avalonia.Headless;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop.Tests.Mocks;

/// <summary>Справжній App зі стилями, але без вікон операційної системи.</summary>
internal static class HeadlessApp
{
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApp));

    public static AppBuilder BuildAvaloniaApp()
    {
        ServiceProvider noServices = new ServiceCollection().BuildServiceProvider();
        AvaloniaHeadlessPlatformOptions options = new() { UseHeadlessDrawing = false };
        return AppBuilder.Configure(() => new App(noServices)).UseSkia().UseHeadless(options).WithInterFont();
    }

    public static async Task RunAsync(Func<Task> test)
    {
        await Session.Dispatch(RunTestAsync, CancellationToken.None);

        async Task<bool> RunTestAsync()
        {
            await test();
            return true;
        }
    }
}
