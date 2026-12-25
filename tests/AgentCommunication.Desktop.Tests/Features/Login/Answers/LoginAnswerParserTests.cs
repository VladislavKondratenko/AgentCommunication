using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Domain.Connection;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Login.Answers;

public sealed class LoginAnswerParserTests
{
    private readonly LoginAnswerParser _parser = new();

    [Theory(DisplayName = "Введене готується до надсилання")]
    [InlineData(LoginAnswerKind.Phone, "+380 (00) 000-00-00", "+380000000000")]
    [InlineData(LoginAnswerKind.Phone, "380000000000", "+380000000000")]
    [InlineData(LoginAnswerKind.Code, " 12 345 ", "12345")]
    [InlineData(LoginAnswerKind.Password, " example ", " example ")]
    public void Parse_ReturnsAnswer(LoginAnswerKind kind, string text, string expected)
    {
        LoginAnswer? answer = _parser.Parse(kind, text);

        Assert.Equal(kind, answer?.Kind);
        Assert.Equal(expected, answer?.Value);
    }

    [Theory(DisplayName = "Порожнє чи не схоже на номер не надсилається")]
    [InlineData(LoginAnswerKind.Phone, "123")]
    [InlineData(LoginAnswerKind.Phone, "телефон")]
    [InlineData(LoginAnswerKind.Code, " ")]
    [InlineData(LoginAnswerKind.Password, "")]
    public void Parse_WhenInvalid_ReturnsNull(LoginAnswerKind kind, string text)
    {
        LoginAnswer? answer = _parser.Parse(kind, text);

        Assert.Null(answer);
    }
}
