using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Cli.Features.Claims.Submit;

internal static class Mapper
{
    public static ClaimDetails MapToClaimDetails(this ParsedArguments arguments)
    {
        return new()
        {
            Summary = arguments.GetValue(ClaimOptions.Summary),
            Context = arguments.GetValueOrEmpty(ClaimOptions.Context),
            Zone = arguments.GetValues(ClaimOptions.Zone),
            Branch = arguments.GetValue(ClaimOptions.Branch),
            Contracts = arguments.GetValues(ClaimOptions.Contract),
            Decisions = arguments.GetValues(ClaimOptions.Decision),
            RoadmapItems = arguments.GetValues(ClaimOptions.Roadmap),
        };
    }
}
