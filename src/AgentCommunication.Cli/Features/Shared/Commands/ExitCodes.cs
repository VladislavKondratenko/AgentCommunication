namespace AgentCommunication.Cli.Features.Shared.Commands;

/// <summary>Коди виходу — частина контракту з хуком і скриптами (A8).</summary>
internal static class ExitCodes
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int UsageError = 2;
    public const int Unavailable = 4;
}
