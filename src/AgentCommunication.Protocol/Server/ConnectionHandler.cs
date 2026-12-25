using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Resources;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Protocol.Server;

internal sealed class ConnectionHandler : IConnectionHandler
{
    private const int DrainBufferSize = 4096;

    private readonly IRequestDispatcher _dispatcher;
    private readonly ChannelOptions _options;
    private readonly ILogger<ConnectionHandler> _logger;

    public ConnectionHandler(IRequestDispatcher dispatcher, ChannelOptions options, ILogger<ConnectionHandler> logger)
    {
        _dispatcher = dispatcher;
        _options = options;
        _logger = logger;
    }

    public async ValueTask RunAsync(Stream connection, CancellationToken cancellationToken)
    {
        try
        {
            await RunCoreAsync(connection, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException)
        {
            _logger.LogDebug("З'єднання закрито до відповіді: {ExceptionType}", exception.GetType());
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "З'єднання завершилося винятком {ExceptionType}: {StackTrace}",
                exception.GetType(),
                exception.StackTrace);
        }
    }

    private async ValueTask RunCoreAsync(Stream connection, CancellationToken cancellationToken)
    {
        // Доки запит не прочитано, мова клієнта невідома.
        CultureInfo.CurrentUICulture = LanguageCultures.English;
        byte[]? requestLine = await ReadRequestAsync(connection, cancellationToken);

        using CancellationTokenSource lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task clientClosing = WaitClientClosingAsync(connection, lifetime).AsTask();
        try
        {
            ChannelResponse response = requestLine is null
                ? BuildTooLargeResponse()
                : await _dispatcher.DispatchAsync(requestLine, lifetime.Token);
            byte[] responseLine = ChannelLine.Build(response);

            // Клієнт закриває з'єднання, коли прочитав відповідь: раніше закривати не можна, бо вона може пропасти.
            lifetime.CancelAfter(_options.ResponseWriteTimeout);
            await connection.WriteAsync(responseLine, lifetime.Token);
            await clientClosing;
        }
        finally
        {
            await lifetime.CancelAsync();
            await clientClosing;
        }
    }

    private async ValueTask<byte[]?> ReadRequestAsync(Stream connection, CancellationToken cancellationToken)
    {
        using CancellationTokenSource reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        reading.CancelAfter(_options.RequestReadTimeout);
        try
        {
            return await ChannelLine.ReadAsync(connection, ChannelLimits.MaximumRequestBytes, reading.Token);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    // Після запиту клієнт нічого не шле, тож кінець потоку означає, що він пішов: обробку треба скасувати.
    private static async ValueTask WaitClientClosingAsync(Stream connection, CancellationTokenSource lifetime)
    {
        byte[] ignored = new byte[DrainBufferSize];
        try
        {
            int readCount;
            do
            {
                readCount = await connection.ReadAsync(ignored, lifetime.Token);
            }
            while (readCount > 0);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException)
        {
            // Розрив і скасування — ті самі «клієнт пішов».
        }

        await lifetime.CancelAsync();
    }

    private static ChannelResponse BuildTooLargeResponse()
    {
        ChannelError error = new() { Code = ErrorCode.InvalidInput, Message = Texts.RequestTooLarge };

        return new ChannelResponse { Error = error };
    }
}
