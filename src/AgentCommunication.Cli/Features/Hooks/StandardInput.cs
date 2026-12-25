using System.Text;

namespace AgentCommunication.Cli.Features.Hooks;

internal sealed class StandardInput : IStandardInput
{
    public async ValueTask<string> ReadAllAsync(CancellationToken cancellationToken)
    {
        // Не Console.In: у Windows він читає кодовою сторінкою консолі й псує шляхи з кирилицею.
        using Stream stream = Console.OpenStandardInput();
        using StreamReader reader = new(stream, Encoding.UTF8);

        return await reader.ReadToEndAsync(cancellationToken);
    }
}
