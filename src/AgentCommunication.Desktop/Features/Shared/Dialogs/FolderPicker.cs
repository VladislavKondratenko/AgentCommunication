using AgentCommunication.Desktop.Resources;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class FolderPicker : IFolderPicker
{
    private readonly IMainWindowProvider _windowProvider;

    public FolderPicker(IMainWindowProvider windowProvider)
    {
        _windowProvider = windowProvider;
    }

    public async ValueTask<string?> PickAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Window owner = _windowProvider.GetMainWindow();
        FolderPickerOpenOptions options = new() { Title = Texts.PickFolderTitle, AllowMultiple = false };

        IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider.OpenFolderPickerAsync(options);
        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }
}
