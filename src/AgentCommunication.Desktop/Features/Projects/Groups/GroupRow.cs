using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Група у списку вибору; IsSuggested — назва схожа на репозиторій.</summary>
internal sealed record class GroupRow
{
    public required GroupSummary Group { get; init; }
    public required bool IsSuggested { get; init; }
    public string Info => IsSupergroup ? MemberCountText.Format(Group.MemberCount) : Texts.GroupNotSupergroup;
    public string Title => Group.Title;
    public string Initial => RepositoryTitle.ExtractInitial(Group.Title);
    public bool IsSupergroup => Group.IsSupergroup;
}
