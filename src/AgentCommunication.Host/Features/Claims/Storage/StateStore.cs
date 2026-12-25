using System.Text.Json;
using System.Text.Json.Serialization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Resources;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Claims.Storage;

internal sealed class StateStore<TState> : IStateStore<TState>, IDisposable
    where TState : class, IStoredState, new()
{
    private const string TemporarySuffix = ".tmp";
    private const int SingleWriter = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;
    private readonly Lock _stateLock = new();
    private readonly SemaphoreSlim _writeGate = new(SingleWriter, SingleWriter);

    private TState? _state;

    public StateStore(IOptions<ProjectStoreOptions> options)
    {
        _path = Path.Combine(options.Value.DataFolder, TState.FileName);
    }

    public TState GetState()
    {
        lock (_stateLock)
        {
            _state ??= LoadState();
            return _state;
        }
    }

    public async ValueTask UpdateAsync(Func<TState, TState> change, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken);
        try
        {
            TState current = GetState();
            TState changed = change(current);
            if (ReferenceEquals(current, changed) is false)
            {
                WriteState(changed);
                SetState(changed);
            }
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

    private void SetState(TState state)
    {
        lock (_stateLock)
        {
            _state = state;
        }
    }

    private TState LoadState()
    {
        if (File.Exists(_path) is false)
        {
            return new();
        }

        try
        {
            string json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<TState>(json, JsonOptions) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            // Мовчки почати з порожнього стану означало б загубити задачі, які ще ніхто не прочитав.
            string message = Texts.Format(Texts.Claims_StateBroken, _path);
            throw new DomainException(ErrorCode.Internal, message);
        }
    }

    private void WriteState(TState state)
    {
        string temporaryPath = $"{_path}{TemporarySuffix}";
        using (FileStream stream = new(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, state, JsonOptions);
            // Без цього після збою живлення заміна могла б указувати на ще не записаний вміст.
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporaryPath, _path, overwrite: true);
    }
}
