namespace AgentCommunication.Desktop.Features.Projects;

/// <summary>Коротка назва для екрана: з «owner/Bookstore» — «Bookstore».</summary>
internal static class RepositoryTitle
{
    private const char OwnerSeparator = '/';

    public static string Extract(string repositoryName)
    {
        string title = repositoryName[(repositoryName.LastIndexOf(OwnerSeparator) + 1)..];
        return title.Length == 0 ? repositoryName : title;
    }

    public static string ExtractInitial(string title)
    {
        string trimmed = title.Trim();
        return trimmed.Length == 0 ? string.Empty : char.ToUpperInvariant(trimmed[0]).ToString();
    }
}
