using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Login.Answers;

internal static class AnswerStepTexts
{
    private const string PhonePlaceholder = "+380 00 000 00 00";
    private const string CodePlaceholder = "12345";

    public static AnswerStepText Build(LoginAnswerKind kind)
    {
        return kind switch
        {
            LoginAnswerKind.Phone => BuildPhone(),
            LoginAnswerKind.Code => BuildCode(),
            LoginAnswerKind.Password => BuildPassword(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Невідомий вид відповіді."),
        };
    }

    private static AnswerStepText BuildPhone()
    {
        return new()
        {
            Title = Texts.PhoneTitle,
            Hint = Texts.PhoneHint,
            FieldLabel = Texts.PhoneLabel,
            Placeholder = PhonePlaceholder,
            ActionText = Texts.Next,
            InvalidText = Texts.PhoneInvalid,
        };
    }

    private static AnswerStepText BuildCode()
    {
        return new()
        {
            Title = Texts.CodeTitle,
            Hint = Texts.CodeHint,
            FieldLabel = Texts.CodeLabel,
            Placeholder = CodePlaceholder,
            ActionText = Texts.Next,
            InvalidText = Texts.CodeInvalid,
        };
    }

    private static AnswerStepText BuildPassword()
    {
        return new()
        {
            Title = Texts.PasswordTitle,
            Hint = Texts.PasswordHint,
            FieldLabel = Texts.PasswordLabel,
            Placeholder = string.Empty,
            ActionText = Texts.SignIn,
            InvalidText = Texts.PasswordInvalid,
        };
    }
}
