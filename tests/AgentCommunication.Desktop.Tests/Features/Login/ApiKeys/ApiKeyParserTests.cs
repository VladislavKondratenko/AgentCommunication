using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Login.ApiKeys;

public sealed class ApiKeyParserTests
{
    private readonly ApiKeyParser _parser = new();

    [Fact(DisplayName = "Пробіли довкола вставленого не заважають")]
    public void Parse_TrimsSpaces()
    {
        const int expectedId = 1234567;

        ApiKeyParseResult result = _parser.Parse($" {Samples.ApiId} ", $"{Samples.ApiHash}\n");

        Assert.Equal(expectedId, result.Key?.ApiId);
        Assert.Equal(Samples.ApiHash, result.Key?.ApiHash);
    }

    [Theory(DisplayName = "Не ключ: пояснення без введеного значення")]
    [InlineData("", Samples.ApiHash)]
    [InlineData("0", Samples.ApiHash)]
    [InlineData("12a", Samples.ApiHash)]
    [InlineData(Samples.ApiId, "0123")]
    [InlineData(Samples.ApiId, "zzzz456789abcdef0123456789abcdef")]
    public void Parse_WhenInvalid_ReturnsReason(string apiId, string apiHash)
    {
        ApiKeyParseResult result = _parser.Parse(apiId, apiHash);

        Assert.Null(result.Key);
        Assert.False(string.IsNullOrEmpty(result.ErrorText));
    }
}
