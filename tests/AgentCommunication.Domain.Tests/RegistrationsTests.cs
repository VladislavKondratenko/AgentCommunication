using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgentCommunication.Domain.Tests;

public sealed class RegistrationsTests
{
    [Theory(DisplayName = "Кожне доменне правило зареєстровано через інтерфейс")]
    [InlineData(typeof(IClaimMessageFormatter))]
    [InlineData(typeof(IClaimHistoryReader))]
    [InlineData(typeof(IClaimOverlapFinder))]
    [InlineData(typeof(ITopicReplyCounter))]
    [InlineData(typeof(IMarkupParser))]
    [InlineData(typeof(ITaskMessageParser))]
    public void AddDomain_WhenCalled(Type serviceType)
    {
        ServiceCollection services = [];

        services.AddDomain();

        Assert.Single(services, x => x.ServiceType == serviceType);
    }
}
