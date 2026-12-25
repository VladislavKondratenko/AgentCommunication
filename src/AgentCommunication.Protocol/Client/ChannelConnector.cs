using System.IO.Pipes;
using System.Net.Sockets;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Resources;

namespace AgentCommunication.Protocol.Client;

internal sealed class ChannelConnector : IChannelConnector
{
    private const string LocalMachine = ".";
    private const PipeOptions ClientOptions = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    private readonly ChannelOptions _options;
    private readonly IHostLauncher _launcher;

    public ChannelConnector(ChannelOptions options, IHostLauncher launcher)
    {
        _options = options;
        _launcher = launcher;
    }

    public async ValueTask<Stream> OpenAsync(CancellationToken cancellationToken)
    {
        Stream? running = await TryConnectAsync(_options.ConnectTimeout, cancellationToken);
        if (running is not null)
        {
            return running;
        }

        _launcher.Launch();
        Stream? started = await TryConnectAsync(_options.StartupTimeout, cancellationToken);

        return started ?? throw new DomainException(ErrorCode.HostUnavailable, Texts.HostNotResponding);
    }

    private async ValueTask<Stream?> TryConnectAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        NamedPipeClientStream stream = new(LocalMachine, _options.PipeName, PipeDirection.InOut, ClientOptions);
        bool isConnected = false;
        try
        {
            await stream.ConnectAsync(timeout, cancellationToken);
            isConnected = true;
            return stream;
        }
        catch (TimeoutException)
        {
            return null;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SocketException or IOException)
        {
            throw BuildConnectError(exception);
        }
        finally
        {
            if (isConnected is false)
            {
                await stream.DisposeAsync();
            }
        }
    }

    // CurrentUserOnly у Windows звіряє й рівень прав, тож Host адміністратора недоступний звичайному вікну.
    private static DomainException BuildConnectError(Exception exception)
    {
        bool isDenied = exception is UnauthorizedAccessException or SocketException { SocketErrorCode: SocketError.AccessDenied };
        string message = isDenied ? Texts.ChannelAccessDenied : Texts.ChannelUnavailable;

        return new DomainException(ErrorCode.HostUnavailable, message);
    }
}
