using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Domain.Connection;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop.Features.Login;

internal sealed class LoginStepFactory : ILoginStepFactory
{
    private readonly IServiceProvider _services;

    public LoginStepFactory(IServiceProvider services)
    {
        _services = services;
    }

    public LoginStepViewModel CreateStep(LoginStepKind kind)
    {
        return kind switch
        {
            LoginStepKind.Connecting => _services.GetRequiredService<ConnectingStepViewModel>(),
            LoginStepKind.ApiKey => _services.GetRequiredService<KeyStepViewModel>(),
            LoginStepKind.QrCode => _services.GetRequiredService<QrStepViewModel>(),
            LoginStepKind.Phone => CreateAnswerStep(LoginAnswerKind.Phone),
            LoginStepKind.Code => CreateAnswerStep(LoginAnswerKind.Code),
            LoginStepKind.Password => CreateAnswerStep(LoginAnswerKind.Password),
            LoginStepKind.Failed => _services.GetRequiredService<FailedStepViewModel>(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Невідомий крок підключення."),
        };
    }

    private AnswerStepViewModel CreateAnswerStep(LoginAnswerKind kind)
    {
        return ActivatorUtilities.CreateInstance<AnswerStepViewModel>(_services, kind);
    }
}
