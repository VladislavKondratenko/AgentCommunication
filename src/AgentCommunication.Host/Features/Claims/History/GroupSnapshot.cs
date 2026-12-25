using System.Collections.Immutable;
using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Claims.History;

/// <summary>Відома історія групи. Повною вона є лише для того з'єднання, за якого її прочитано.</summary>
internal sealed record class GroupSnapshot
{
    /// <summary>Номер з'єднання, за якого історію прочитано повністю; <c>null</c> — ще не читали.</summary>
    public long? LoadedVersion { get; init; }
    public ImmutableSortedDictionary<long, GroupMessage> Messages { get; init; } =
        ImmutableSortedDictionary<long, GroupMessage>.Empty;
}
