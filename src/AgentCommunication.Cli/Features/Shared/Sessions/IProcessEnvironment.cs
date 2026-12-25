namespace AgentCommunication.Cli.Features.Shared.Sessions;

/// <summary>Оточення процесу: змінні середовища, поточна тека й шлях до самої програми.</summary>
internal interface IProcessEnvironment
{
    public string CurrentFolder { get; }
    public string? ProgramPath { get; }
    public string? FindVariable(string name);
}
