using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

internal sealed class GroupRowBuilder : IGroupRowBuilder
{
    public IReadOnlyList<GroupRow> Build(IReadOnlyList<GroupSummary> groups, string repositoryTitle)
    {
        GroupSummary? suggested = FindSuggested(groups, repositoryTitle);
        return
        [
            .. groups
                .Select(group => BuildRow(group, suggested))
                .OrderByDescending(row => row.IsSuggested)
                .ThenBy(row => row.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Group.Id),
        ];
    }

    // Найкоротша схожа назва: «Bookstore — агенти» ближча до «Bookstore», ніж довга назва, де це слово трапилося.
    private static GroupSummary? FindSuggested(IReadOnlyList<GroupSummary> groups, string repositoryTitle)
    {
        string wanted = NormalizeTitle(repositoryTitle);
        if (wanted.Length == 0)
        {
            return null;
        }

        return groups
            .Where(group => group.IsSupergroup)
            .Where(group => NormalizeTitle(group.Title).Contains(wanted, StringComparison.Ordinal))
            .OrderBy(group => group.Title.Length)
            .ThenBy(group => group.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Id)
            .FirstOrDefault();
    }

    private static string NormalizeTitle(string title)
    {
        IEnumerable<char> letters = title.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant);
        return string.Join(string.Empty, letters);
    }

    private static GroupRow BuildRow(GroupSummary group, GroupSummary? suggested)
    {
        return new()
        {
            Group = group,
            IsSuggested = group.Id == suggested?.Id,
        };
    }
}
