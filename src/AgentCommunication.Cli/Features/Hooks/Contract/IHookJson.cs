namespace AgentCommunication.Cli.Features.Hooks.Contract;

/// <summary>Переклад між JSON Claude Code і моделями хука.</summary>
internal interface IHookJson
{
    public HookInput Parse(string json);
    public string Serialize(HookOutput output);
}
