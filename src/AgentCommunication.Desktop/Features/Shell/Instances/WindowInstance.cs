using System.IO.Pipes;
using System.Net.Sockets;
using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Desktop.Features.Shell.Instances;

// Єдиність гарантує замок на файлі: система знімає його навіть після аварійного завершення. Канал лише просить уже
// відкрите вікно показатися: байт туди — «покажися», байт назад — «показалося», інших даних у ньому немає.
internal sealed class WindowInstance : IWindowInstance, IDisposable
{
    private const string LockFileName = "window.lock";
    private const string LocalMachine = ".";
    private const int SingleListener = 1;
    private const PipeOptions CurrentUserPipe = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    private readonly WindowInstanceOptions _options;

    private FileStream? _lock;

    public WindowInstance(WindowInstanceOptions options)
    {
        _options = options;
    }

    public event EventHandler? OpenRequested;

    public async ValueTask<bool> TryStartAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        waiting.CancelAfter(_options.StartTimeout);
        while (waiting.IsCancellationRequested is false)
        {
            _lock = TryAcquireLock();
            if (_lock is not null)
            {
                return true;
            }

            bool isOpened = await TryOpenRunningAsync(waiting.Token);
            if (isOpened)
            {
                return false;
            }
        }

        // Перше вікно зависло або теку не можна замкнути: друге вікно краще, ніж жодного.
        cancellationToken.ThrowIfCancellationRequested();
        return true;
    }

    public async ValueTask WatchAsync(CancellationToken cancellationToken)
    {
        while (cancellationToken.IsCancellationRequested is false)
        {
            bool isAccepted = await RunPipeAsync(AcceptRequestAsync, cancellationToken);
            if (isAccepted is false)
            {
                await WaitToRetryAsync(cancellationToken);
            }
        }
    }

    public void Dispose() => _lock?.Dispose();

    private FileStream? TryAcquireLock()
    {
        try
        {
            DataFolder.Create(_options.DataFolder);
            string lockPath = Path.Combine(_options.DataFolder, LockFileName);
            return new(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async ValueTask<bool> TryOpenRunningAsync(CancellationToken cancellationToken)
    {
        bool isOpened = await RunPipeAsync(RequestOpenAsync, cancellationToken);
        if (isOpened is false)
        {
            await WaitToRetryAsync(cancellationToken);
        }

        return isOpened;
    }

    private async ValueTask RequestOpenAsync(CancellationToken cancellationToken)
    {
        await using NamedPipeClientStream client = new(LocalMachine, _options.PipeName, PipeDirection.InOut, CurrentUserPipe);
        await client.ConnectAsync(_options.ConnectTimeout, cancellationToken);
        ForegroundPermission.Grant();
        await client.WriteAsync(new byte[1], cancellationToken);
        await client.ReadExactlyAsync(new byte[1], cancellationToken);
    }

    private async ValueTask AcceptRequestAsync(CancellationToken cancellationToken)
    {
        await using NamedPipeServerStream listener = new(
            _options.PipeName,
            PipeDirection.InOut,
            SingleListener,
            PipeTransmissionMode.Byte,
            CurrentUserPipe);
        await listener.WaitForConnectionAsync(cancellationToken);

        // Той, хто підключився й замовк, не має зупинити приймання наступних запусків.
        using CancellationTokenSource replying = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        replying.CancelAfter(_options.ReplyTimeout);
        await listener.ReadExactlyAsync(new byte[1], replying.Token);
        OpenRequested?.Invoke(this, EventArgs.Empty);
        await listener.WriteAsync(new byte[1], replying.Token);
    }

    // Збій каналу — не причина не відкрити вікна: пробуємо ще раз.
    private static async ValueTask<bool> RunPipeAsync(
        Func<CancellationToken, ValueTask> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SocketException
            or TimeoutException or OperationCanceledException)
        {
            return false;
        }
    }

    private async ValueTask WaitToRetryAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(_options.RetryDelay, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
