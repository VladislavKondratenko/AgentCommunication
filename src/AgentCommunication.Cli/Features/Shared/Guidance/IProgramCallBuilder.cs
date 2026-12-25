namespace AgentCommunication.Cli.Features.Shared.Guidance;

/// <summary>Складає виклик цієї програми, придатний для Git Bash, zsh і sh: agentcomm у PATH може не бути.</summary>
internal interface IProgramCallBuilder
{
    public string BuildCall();
}
