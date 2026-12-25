using AgentCommunication.Cli.Features.Shared.Sessions;

namespace AgentCommunication.Cli.Features.Shared.Guidance;

internal sealed class ProgramCallBuilder : IProgramCallBuilder
{
    private const string FallbackName = "agentcomm";
    private const string Quote = "'";
    private const string EscapedQuote = @"'\''";
    private const char ForwardSlash = '/';

    private readonly IProcessEnvironment _environment;

    public ProgramCallBuilder(IProcessEnvironment environment)
    {
        _environment = environment;
    }

    public string BuildCall()
    {
        string? path = _environment.ProgramPath;
        if (string.IsNullOrEmpty(path))
        {
            return FallbackName;
        }

        // На macOS зворотна риска може бути частиною назви, тож змінюється лише розділювач системи.
        // Лапки одинарні: у подвійних оболонка підставила б «$» зі шляху.
        string unified = path.Replace(Path.DirectorySeparatorChar, ForwardSlash);
        string escaped = unified.Replace(Quote, EscapedQuote);

        return $"{Quote}{escaped}{Quote}";
    }
}
