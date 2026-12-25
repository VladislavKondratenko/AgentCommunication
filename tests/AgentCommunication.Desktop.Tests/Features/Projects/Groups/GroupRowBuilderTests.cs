using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Groups;

public sealed class GroupRowBuilderTests
{
    private const string RepositoryTitle = "Bookstore";

    private readonly GroupRowBuilder _builder = new();

    [Fact(DisplayName = "Супергрупа зі схожою назвою перша, решта за назвою")]
    public void Build_PutsSimilarFirst()
    {
        long[] expectedOrder = [1, 4, 2, 3, 5];

        IReadOnlyList<GroupRow> rows = _builder.Build(Samples.Groups, RepositoryTitle);

        IEnumerable<long> order = rows.Select(row => row.Group.Id);
        GroupRow suggested = Assert.Single(rows, row => row.IsSuggested);
        Assert.Equal(expectedOrder, order);
        Assert.Equal(Samples.BookstoreGroupId, suggested.Group.Id);
    }

    [Fact(DisplayName = "Порядок відповіді Telegram не впливає на список")]
    public void Build_WhenInputReordered_IsSame()
    {
        IReadOnlyList<GroupSummary> reordered = [.. Samples.Groups.Reverse()];

        IReadOnlyList<GroupRow> direct = _builder.Build(Samples.Groups, RepositoryTitle);
        IReadOnlyList<GroupRow> reversed = _builder.Build(reordered, RepositoryTitle);

        Assert.Equal(direct, reversed);
    }

    [Fact(DisplayName = "Звичайну групу не пропонуємо, навіть якщо назва збігається")]
    public void Build_WhenOnlyBasicGroupMatches_SuggestsNothing()
    {
        GroupSummary basicGroup = new() { Id = 1, Title = RepositoryTitle, MemberCount = 2, IsSupergroup = false };

        IReadOnlyList<GroupRow> rows = _builder.Build([basicGroup], RepositoryTitle);

        Assert.DoesNotContain(rows, row => row.IsSuggested);
    }
}
