using System.Text.Json.Nodes;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Skills;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Hooks;

public sealed class HookInstallerQueueTests
{
    private const string Root = "/work/budget";

    private readonly IHookSettingsFile _file = Substitute.For<IHookSettingsFile>();
    private readonly IHookSettingsEditor _editor = Substitute.For<IHookSettingsEditor>();
    private readonly ISkillInstaller _skillInstaller = Substitute.For<ISkillInstaller>();

    [Fact(DisplayName = "Вимкнення чекає кінця оновлення скіла на старті, інакше скіл повернувся б після нього")]
    public async Task Remove_WhenSkillIsBeingUpdated()
    {
        JsonObject settings = [];
        TaskCompletionSource<SkillChange?> search = new();
        ValueTask<SkillChange?> pendingSearch = new(search.Task);
        _file.LoadAsync(Root, Arg.Any<CancellationToken>()).Returns(settings);
        _editor.HasOwnHooks(settings).Returns(true);
        _editor.HasLatestHooks(settings).Returns(true);
        _skillInstaller.FindInstallChangeAsync(Root, Arg.Any<CancellationToken>()).Returns(pendingSearch);
        using HookInstaller installer = CreateInstaller();

        Task updating = installer.UpdateAsync(Root, CancellationToken.None).AsTask();
        Task removing = installer.RemoveHooksAsync(Root, CancellationToken.None).AsTask();
        await _skillInstaller.DidNotReceive().FindRemovalChangeAsync(Root, Arg.Any<CancellationToken>());
        search.SetResult(null);
        await Task.WhenAll(updating, removing);

        await _skillInstaller.Received(1).FindRemovalChangeAsync(Root, Arg.Any<CancellationToken>());
    }

    private HookInstaller CreateInstaller()
    {
        HookOptions hookOptions = new();
        IOptions<HookOptions> options = Options.Create(hookOptions);
        IUntrackedFileGuard guard = Substitute.For<IUntrackedFileGuard>();
        IGitExcludeWriter excludeWriter = Substitute.For<IGitExcludeWriter>();
        return new(options, _file, _editor, guard, excludeWriter, _skillInstaller);
    }
}
