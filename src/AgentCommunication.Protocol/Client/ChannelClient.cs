using System.Globalization;
using System.Text.Json;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Resources;

namespace AgentCommunication.Protocol.Client;

internal sealed class ChannelClient : IChannelClient
{
    private readonly IChannelConnector _connector;

    public ChannelClient(IChannelConnector connector)
    {
        _connector = connector;
    }

    public async ValueTask ExecuteAsync(ProtocolMethod method, CancellationToken cancellationToken)
    {
        ChannelRequest request = BuildRequest(method);
        await SendAsync(request, cancellationToken);
    }

    public async ValueTask ExecuteAsync<TRequest>(ProtocolMethod method, TRequest request, CancellationToken cancellationToken)
    {
        ChannelRequest channelRequest = BuildRequest(method, request);
        await SendAsync(channelRequest, cancellationToken);
    }

    public async ValueTask<TResult> GetAsync<TResult>(ProtocolMethod method, CancellationToken cancellationToken)
    {
        ChannelRequest request = BuildRequest(method);
        ChannelResponse response = await SendAsync(request, cancellationToken);

        return ReadResult<TResult>(response);
    }

    public async ValueTask<TResult> GetAsync<TRequest, TResult>(
        ProtocolMethod method,
        TRequest request,
        CancellationToken cancellationToken)
    {
        ChannelRequest channelRequest = BuildRequest(method, request);
        ChannelResponse response = await SendAsync(channelRequest, cancellationToken);

        return ReadResult<TResult>(response);
    }

    private static ChannelRequest BuildRequest(ProtocolMethod method)
    {
        CultureInfo culture = LanguageCultures.FindSupported(CultureInfo.CurrentUICulture);

        return new ChannelRequest { Method = method, Language = culture.Name };
    }

    private static ChannelRequest BuildRequest<TRequest>(ProtocolMethod method, TRequest request)
    {
        return BuildRequest(method) with
        {
            Payload = JsonSerializer.SerializeToElement(request, ChannelJson.Options),
        };
    }

    private async ValueTask<ChannelResponse> SendAsync(ChannelRequest request, CancellationToken cancellationToken)
    {
        byte[] requestLine = ChannelLine.Build(request);
        if (requestLine.Length > ChannelLimits.MaximumRequestBytes)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.RequestTooLarge);
        }

        await using Stream stream = await _connector.OpenAsync(cancellationToken);
        byte[] responseLine = await SendLineAsync(stream, requestLine, cancellationToken);
        ChannelResponse response = ReadMessage<ChannelResponse>(responseLine);
        if (response.Error is not null)
        {
            throw new DomainException(response.Error.Code, response.Error.Message);
        }

        return response;
    }

    private static async ValueTask<byte[]> SendLineAsync(Stream stream, byte[] requestLine, CancellationToken cancellationToken)
    {
        try
        {
            await stream.WriteAsync(requestLine, cancellationToken);
            return await ChannelLine.ReadAsync(stream, ChannelLimits.MaximumResponseBytes, cancellationToken);
        }
        catch (InvalidDataException)
        {
            throw new DomainException(ErrorCode.Internal, Texts.ResponseTooLarge);
        }
        catch (IOException)
        {
            throw new DomainException(ErrorCode.DeliveryUnknown, Texts.DeliveryUnknown);
        }
    }

    private static TResult ReadResult<TResult>(ChannelResponse response)
    {
        if (response.Payload is null)
        {
            throw BuildUnreadableResponseError();
        }

        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(response.Payload.Value, ChannelJson.Options);

        return ReadMessage<TResult>(payload);
    }

    private static T ReadMessage<T>(byte[] json)
    {
        try
        {
            T? message = JsonSerializer.Deserialize<T>(json, ChannelJson.Options);
            return message ?? throw BuildUnreadableResponseError();
        }
        catch (JsonException)
        {
            throw BuildUnreadableResponseError();
        }
    }

    private static DomainException BuildUnreadableResponseError()
    {
        return new DomainException(ErrorCode.Internal, Texts.ResponseNotRecognized);
    }
}
