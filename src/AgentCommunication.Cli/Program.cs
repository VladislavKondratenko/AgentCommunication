using System.Text;
using AgentCommunication.Cli;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Protocol;
using Microsoft.Extensions.DependencyInjection;

// Без цього консоль Windows псує кирилицю й 🤖 у виводі.
Console.OutputEncoding = Encoding.UTF8;

ServiceCollection services = new();
services.AddProtocolClient();
services.AddCli();

await using ServiceProvider provider = services.BuildServiceProvider();
ICliApplication application = provider.GetRequiredService<ICliApplication>();
CommandResult result = await application.RunAsync(args, CancellationToken.None);

if (result.Output.Length > 0)
{
    Console.Out.WriteLine(result.Output);
}

if (result.Diagnostic.Length > 0)
{
    Console.Error.WriteLine(result.Diagnostic);
}

return result.ExitCode;
