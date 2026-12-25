using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Validators;
using AgentCommunication.Protocol.Window;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Validators;

public sealed class ProjectChangeValidatorTests
{
    private const string RepositoryName = "acme/budget";

    private readonly ProjectChangeValidator _validator = new();

    [Theory(DisplayName = "Ліміт, менший за одиницю, відхиляється")]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_WhenLimitIsTooSmall(int limit)
    {
        ProjectChange change = new() { RepositoryName = RepositoryName, DailyLimit = limit };

        DomainException exception = Assert.Throws<DomainException>(() => _validator.Validate(change));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Theory(DisplayName = "Ліміт від одиниці й відсутній ліміт дозволено")]
    [InlineData(1)]
    [InlineData(null)]
    public void Validate_WhenLimitIsAllowed(int? limit)
    {
        ProjectChange change = new() { RepositoryName = RepositoryName, DailyLimit = limit };

        Exception? exception = Record.Exception(() => _validator.Validate(change));

        Assert.Null(exception);
    }
}
