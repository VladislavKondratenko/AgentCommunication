using System.Text.Json;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Hooks.Contract;

internal sealed class HookJson : IHookJson
{
    private static readonly JsonSerializerOptions InputOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private static readonly JsonSerializerOptions OutputOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly ISessionIdValidator _sessionIdValidator;

    public HookJson(ISessionIdValidator sessionIdValidator)
    {
        _sessionIdValidator = sessionIdValidator;
    }

    public HookInput Parse(string json)
    {
        HookInput input = JsonSerializer.Deserialize<HookInput>(json, InputOptions)
            ?? throw new DomainException(ErrorCode.InvalidInput, Texts.HookInputEmpty);
        _sessionIdValidator.Validate(input.SessionId);

        return input;
    }

    public string Serialize(HookOutput output)
    {
        return JsonSerializer.Serialize(output, OutputOptions);
    }
}
