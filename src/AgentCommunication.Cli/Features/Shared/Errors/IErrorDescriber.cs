namespace AgentCommunication.Cli.Features.Shared.Errors;

/// <summary>Текст помилки для stderr: без подробиць, які могли б містити зайве (A15).</summary>
internal interface IErrorDescriber
{
    public string Describe(Exception exception);
}
