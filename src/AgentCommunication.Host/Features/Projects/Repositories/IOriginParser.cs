namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Назва owner/repo з тексту .git/config; null — адреси origin немає, вона іншого виду або веде не на GitHub.</summary>
internal interface IOriginParser
{
    public string? FindRepositoryName(string gitConfig);
}
