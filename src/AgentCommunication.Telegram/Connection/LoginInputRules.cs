using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Перевірка введеного у вікні: помилка тут зрозуміліша, ніж відмова бібліотеки.</summary>
internal static class LoginInputRules
{
    // Довжина api_hash на my.telegram.org; бібліотека ще й шифрує ним сесію, тож інша довжина ламає її.
    private const int ApiHashLength = 32;

    public static ApiKey NormalizeKey(ApiKey key)
    {
        string apiHash = key.ApiHash.Trim().ToLowerInvariant();
        bool isValid = key.ApiId > 0 && apiHash.Length == ApiHashLength && apiHash.All(char.IsAsciiHexDigit);
        return isValid
            ? new() { ApiId = key.ApiId, ApiHash = apiHash }
            : throw new DomainException(ErrorCode.InvalidInput, Texts.KeyInvalid);
    }

    public static LoginAnswer NormalizeAnswer(LoginAnswer answer)
    {
        // Пробіли в паролі можуть бути його частиною, а в номері й коді — лише оформлення.
        string value = answer.Kind == LoginAnswerKind.Password
            ? answer.Value
            : RemoveFormatting(answer.Value);
        return value.Length > 0
            ? answer with { Value = value }
            : throw new DomainException(ErrorCode.InvalidInput, Texts.AnswerEmpty);
    }

    private static string RemoveFormatting(string text)
    {
        char[] meaningful = [.. text.Where(IsMeaningful)];
        return new(meaningful);
    }

    private static bool IsMeaningful(char symbol) => char.IsLetterOrDigit(symbol) || symbol == '+';
}
