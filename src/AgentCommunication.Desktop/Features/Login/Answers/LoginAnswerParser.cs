using System.Text.RegularExpressions;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Login.Answers;

internal sealed partial class LoginAnswerParser : ILoginAnswerParser
{
    private const string PhonePrefix = "+";

    public LoginAnswer? Parse(LoginAnswerKind kind, string text)
    {
        string? value = kind switch
        {
            LoginAnswerKind.Phone => ParsePhone(text),
            LoginAnswerKind.Code => ParseCode(text),
            // Пароль може починатися чи закінчуватися пробілом, тож його не чистимо.
            LoginAnswerKind.Password => text.Length == 0 ? null : text,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Невідомий вид відповіді."),
        };

        return value is null ? null : new() { Kind = kind, Value = value };
    }

    private static string? ParsePhone(string text)
    {
        string digits = MatchSeparator().Replace(text, string.Empty).TrimStart(PhonePrefix[0]);
        return MatchPhoneDigits().IsMatch(digits) ? $"{PhonePrefix}{digits}" : null;
    }

    private static string? ParseCode(string text)
    {
        string code = MatchSeparator().Replace(text, string.Empty);
        return code.Length == 0 ? null : code;
    }

    [GeneratedRegex(@"[\s()\-]")]
    private static partial Regex MatchSeparator();

    // Довжина міжнародного номера за E.164 — до 15 цифр.
    [GeneratedRegex("^[0-9]{7,15}$")]
    private static partial Regex MatchPhoneDigits();
}
