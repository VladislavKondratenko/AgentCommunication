using System.Globalization;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Відповіді на запити бібліотеки. На запит коду чи пароля не можна повертати null: бібліотека тоді питає в консолі.
/// </summary>
internal sealed class ClientSettings
{
    private const string DeviceModel = "Agent Communication";
    // Без цього значення відновлення входу звіряє номер телефону, якого ми не зберігаємо.
    private const string AnyUser = "-1";

    private readonly GatewayRequest _request;
    private readonly LibraryCallRunner _calls;
    private volatile string? _phone;

    public ClientSettings(GatewayRequest request, LibraryCallRunner calls)
    {
        _request = request;
        _calls = calls;
    }

    public void SetPhone(string phone)
    {
        _phone = phone;
    }

    public string? ReadSetting(string name)
    {
        return name switch
        {
            "api_id" => _request.Key.ApiId.ToString(CultureInfo.InvariantCulture),
            "api_hash" => _request.Key.ApiHash,
            "device_model" => DeviceModel,
            "user_id" => AnyUser,
            "phone_number" => _phone ?? throw new GatewayException(GatewayFailure.Revoked, NoticeCode.LoginRevoked),
            "verification_code" => RequestAnswer(LoginAnswerKind.Code),
            "password" => RequestAnswer(LoginAnswerKind.Password),
            // Порожня відповідь — «перевірки Firebase немає»: бібліотека просить надіслати код іншим способом.
            "firebase" => string.Empty,
            "email_verification_code" => throw new GatewayException(GatewayFailure.Rejected, NoticeCode.EmailRequired),
            "first_name" or "last_name" =>
                throw new GatewayException(GatewayFailure.InvalidPhone, NoticeCode.PhoneUnregistered),
            _ => null,
        };
    }

    private string RequestAnswer(LoginAnswerKind kind)
    {
        _calls.AcceptQuestion();
        return _request.RequestAnswer(kind);
    }
}
