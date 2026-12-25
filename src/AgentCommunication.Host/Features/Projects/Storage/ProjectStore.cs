using System.Text.Json;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Projects.Storage;

internal sealed class ProjectStore : IProjectStore, IDisposable
{
    private const string FileName = "projects.json";
    private const string TemporarySuffix = ".tmp";
    private const int SingleWriter = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
    };

    private readonly string _path;
    private readonly Lock _stateLock = new();
    private readonly SemaphoreSlim _writeGate = new(SingleWriter, SingleWriter);

    private IReadOnlyList<ProjectSettings>? _projects;

    public ProjectStore(IOptions<ProjectStoreOptions> options)
    {
        _path = Path.Combine(options.Value.DataFolder, FileName);
    }

    public IReadOnlyList<ProjectSettings> GetProjects()
    {
        lock (_stateLock)
        {
            _projects ??= LoadProjects();
            return _projects;
        }
    }

    public async ValueTask UpdateAsync(
        Func<IReadOnlyList<ProjectSettings>, IReadOnlyList<ProjectSettings>> change, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken);
        try
        {
            IReadOnlyList<ProjectSettings> current = GetProjects();
            IReadOnlyList<ProjectSettings> changed = change(current);
            await WriteProjectsAsync(changed, cancellationToken);
            SetProjects(changed);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    public void Dispose()
    {
        _writeGate.Dispose();
    }

    private void SetProjects(IReadOnlyList<ProjectSettings> projects)
    {
        lock (_stateLock)
        {
            _projects = projects;
        }
    }

    private IReadOnlyList<ProjectSettings> LoadProjects()
    {
        if (File.Exists(_path) is false)
        {
            return [];
        }

        try
        {
            return ReadProjects();
        }
        catch (JsonException)
        {
            // Порожній список замість помилки стер би налаштування людини при першому ж записі.
            string message = Texts.Format(Texts.ProjectsFileBroken, _path);
            throw new DomainException(ErrorCode.Internal, message);
        }
    }

    private IReadOnlyList<ProjectSettings> ReadProjects()
    {
        string json = File.ReadAllText(_path);
        ProjectsDocument? document = JsonSerializer.Deserialize<ProjectsDocument>(json, JsonOptions);
        return document?.Projects ?? throw new JsonException();
    }

    private async ValueTask WriteProjectsAsync(IReadOnlyList<ProjectSettings> projects, CancellationToken cancellationToken)
    {
        ProjectsDocument document = new() { Projects = projects };
        string temporaryPath = $"{_path}{TemporarySuffix}";

        await using (FileStream stream = new(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken);
            // Без цього після збою живлення заміна могла б указувати на ще не записаний вміст.
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporaryPath, _path, overwrite: true);
    }
}
