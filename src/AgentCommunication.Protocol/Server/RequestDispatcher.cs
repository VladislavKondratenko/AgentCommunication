using System.Globalization;
using System.Text.Json;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Resources;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Protocol.Server;

internal sealed class RequestDispatcher : IRequestDispatcher
{
    private readonly IMethodTable _methods;
    private readonly ILogger<RequestDispatcher> _logger;

    public RequestDispatcher(IMethodTable methods, ILogger<RequestDispatcher> logger)
    {
        _methods = methods;
        _logger = logger;
    }

    public async ValueTask<ChannelResponse> DispatchAsync(byte[] requestLine, CancellationToken cancellationToken)
    {
        ChannelRequest? request = TryReadRequest(requestLine);

        // Зміна діє лише всередині цього async-методу та його викликів: іншим запитам вона не передається.
        CultureInfo.CurrentUICulture = LanguageCultures.FindByLanguage(request?.Language);
        if (request is null)
        {
            return BuildError(ErrorCode.InvalidInput, Texts.RequestNotRecognized);
        }

        return await InvokeAsync(request, cancellationToken);
    }

    private async ValueTask<ChannelResponse> InvokeAsync(ChannelRequest request, CancellationToken cancellationToken)
    {
        try
        {
            JsonElement? payload = await _methods.InvokeAsync(request, cancellationToken);
            return new ChannelResponse { Payload = payload };
        }
        catch (DomainException exception)
        {
            return BuildError(exception.Code, exception.Message);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            // Текст винятку може містити секрет із запиту (A10), тому в лог іде лише тип і місце.
            _logger.LogError(
                "Дія {Method} завершилася винятком {ExceptionType}: {StackTrace}",
                request.Method,
                exception.GetType(),
                exception.StackTrace);
            return BuildError(ErrorCode.Internal, Texts.InternalError);
        }
    }

    private static ChannelRequest? TryReadRequest(byte[] requestLine)
    {
        try
        {
            return JsonSerializer.Deserialize<ChannelRequest>(requestLine, ChannelJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ChannelResponse BuildError(ErrorCode code, string message)
    {
        ChannelError error = new() { Code = code, Message = message };

        return new ChannelResponse { Error = error };
    }
}
