namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

/// <summary>Перевіряє вставлене зі сторінки Telegram до надсилання: помилку видно одразу.</summary>
internal interface IApiKeyParser
{
    public ApiKeyParseResult Parse(string apiId, string apiHash);
}
