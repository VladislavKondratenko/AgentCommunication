namespace AgentCommunication.Desktop.Features.Login;

/// <summary>Створює модель кроку майстра; кожен крок починається з порожніх полів.</summary>
internal interface ILoginStepFactory
{
    public LoginStepViewModel CreateStep(LoginStepKind kind);
}
