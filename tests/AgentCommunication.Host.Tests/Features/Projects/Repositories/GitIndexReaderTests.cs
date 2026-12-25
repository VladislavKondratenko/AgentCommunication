using System.Text;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Repositories;

public sealed class GitIndexReaderTests : IDisposable
{
    private const string TrackedPath = ".claude/settings.local.json";
    private const string LastTrackedPath = "src/a.txt";
    private const string UntrackedPath = "settings.local.json";

    private readonly TemporaryFolder _folder = new();
    private readonly GitIndexReader _reader = new();

    [Theory(DisplayName = "Відстежуваний файл знайдено в індексі обох форматів")]
    [InlineData(GitIndexExample.PaddedVersion)]
    [InlineData(GitIndexExample.CompressedVersion)]
    public async Task IsTracked_WhenIndexIsReal(string encodedIndex)
    {
        byte[] index = Convert.FromBase64String(encodedIndex);
        await WriteIndexAsync(index);

        bool isTracked = await IsTrackedAsync(TrackedPath);
        bool isLastTracked = await IsTrackedAsync(LastTrackedPath);
        bool isOtherTracked = await IsTrackedAsync(UntrackedPath);

        Assert.True(isTracked);
        Assert.True(isLastTracked);
        Assert.False(isOtherTracked);
    }

    [Fact(DisplayName = "Без індексу нічого не відстежується")]
    public async Task IsTracked_WhenIndexIsMissing()
    {
        bool isTracked = await IsTrackedAsync(TrackedPath);

        Assert.False(isTracked);
    }

    [Fact(DisplayName = "Обрізаний індекс — відмова, а не «не відстежується»")]
    public async Task IsTracked_WhenIndexIsTruncated()
    {
        const int keptLength = 100;
        byte[] index = Convert.FromBase64String(GitIndexExample.PaddedVersion);
        await WriteIndexAsync(index[..keptLength]);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => IsTrackedAsync(LastTrackedPath));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Theory(DisplayName = "Обов'язкове розширення: знайдений файл відстежується, про решту — відмова, а не «ні»")]
    [InlineData("link")]
    [InlineData("sdir")]
    public async Task IsTracked_WhenIndexIsPartial(string extension)
    {
        byte[] index = BuildIndexWithExtension(extension);
        await WriteIndexAsync(index);

        bool isTracked = await IsTrackedAsync(TrackedPath);
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => IsTrackedAsync(UntrackedPath));

        Assert.True(isTracked);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Contains(UntrackedPath, exception.Message, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Необов'язкове розширення не заважає")]
    public async Task IsTracked_WhenExtensionIsOptional()
    {
        byte[] index = BuildIndexWithExtension("TREE");
        await WriteIndexAsync(index);

        bool isTracked = await IsTrackedAsync(UntrackedPath);

        Assert.False(isTracked);
    }

    [Fact(DisplayName = "Репозиторій з об'єктами SHA-256 — відмова")]
    public async Task IsTracked_WhenObjectsAreSha256()
    {
        byte[] index = Convert.FromBase64String(GitIndexExample.PaddedVersion);
        await WriteIndexAsync(index);
        _folder.WriteFile("config", "[extensions]\n\tobjectFormat = sha256\n");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => IsTrackedAsync(UntrackedPath));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    // Розширення порожнє й стоїть, як у git, між записами та контрольною сумою.
    private static byte[] BuildIndexWithExtension(string extension)
    {
        const int checksumLength = 20;
        byte[] index = Convert.FromBase64String(GitIndexExample.PaddedVersion);
        byte[] size = [0, 0, 0, 0];
        return [.. index[..^checksumLength], .. Encoding.ASCII.GetBytes(extension), .. size, .. index[^checksumLength..]];
    }

    private async Task WriteIndexAsync(byte[] index)
    {
        string path = Path.Combine(_folder.Path, "index");
        await File.WriteAllBytesAsync(path, index);
    }

    private async Task<bool> IsTrackedAsync(string relativePath)
    {
        GitFolders folders = new() { Root = _folder.Path, Worktree = _folder.Path, Common = _folder.Path };
        return await _reader.IsTrackedAsync(folders, relativePath, CancellationToken.None);
    }
}
