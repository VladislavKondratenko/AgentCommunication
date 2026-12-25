namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Розібрані аргументи команди.</summary>
internal sealed record class ParsedArguments
{
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Options { get; init; }
    public required IReadOnlyList<string> Positionals { get; init; }

    public IReadOnlyList<string> GetValues(string name)
    {
        return Options.TryGetValue(name, out IReadOnlyList<string>? values) ? values : [];
    }

    public string GetValue(string name)
    {
        return GetValues(name).Single();
    }

    public string? FindValue(string name)
    {
        return GetValues(name).SingleOrDefault();
    }

    public string GetValueOrEmpty(string name)
    {
        return FindValue(name) ?? string.Empty;
    }

    public bool HasOption(string name)
    {
        return Options.ContainsKey(name);
    }
}
