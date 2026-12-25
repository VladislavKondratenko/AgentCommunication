using System.Globalization;
using AgentCommunication.Desktop.Resources;

namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

internal sealed class ApiKeyParser : IApiKeyParser
{
    private const int HashLength = 32;

    public ApiKeyParseResult Parse(string apiId, string apiHash)
    {
        bool isNumber = int.TryParse(apiId.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int parsedId);
        if (isNumber is false || parsedId == 0)
        {
            return new() { ErrorText = Texts.KeyInvalidId };
        }

        string trimmedHash = apiHash.Trim();
        bool isHash = trimmedHash.Length == HashLength && trimmedHash.All(char.IsAsciiHexDigit);
        return isHash
            ? new() { Key = new() { ApiId = parsedId, ApiHash = trimmedHash } }
            : new() { ErrorText = Texts.KeyInvalidHash };
    }
}
