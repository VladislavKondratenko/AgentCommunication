using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Domain.Errors;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Sessions;

public sealed class SessionIdValidatorTests
{
    private readonly SessionIdValidator _validator = new();

    [Theory(DisplayName = "UUID і вигляд session_… приймаються")]
    [InlineData("00893aaf-19fa-41d2-8238-13269b9b3ca0")]
    [InlineData("session_01ABC")]
    public void Validate_WhenIdIsSafe(string sessionId)
    {
        Exception? exception = Record.Exception(() => _validator.Validate(sessionId));

        Assert.Null(exception);
    }

    [Theory(DisplayName = "Символи, небезпечні в команді оболонки, відхиляються")]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("a;rm")]
    [InlineData("$(id)")]
    [InlineData("--done")]
    [InlineData("abc\n")]
    public void Validate_WhenIdIsUnsafe(string sessionId)
    {
        DomainException exception = Assert.Throws<DomainException>(() => _validator.Validate(sessionId));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
