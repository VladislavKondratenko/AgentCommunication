using System.Globalization;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Tests.Mocks;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Server;

public sealed class RequestLanguageTests
{
    private const string EnglishRefusal = "The background process did not recognize the request parameters.";
    private const string UkrainianRefusal = "Фоновий процес не розпізнав параметрів запиту.";

    [Fact(DisplayName = "Два одночасні запити різними мовами: кожен обробляється своєю від початку до кінця")]
    public async Task RunAsync_WhenLanguagesDiffer()
    {
        const string Folder = "D:/repository";
        const string Ukrainian = "uk";
        const string English = "en";
        const int RequestCount = 2;
        await using TestChannel channel = new();
        using CountdownEvent started = new(RequestCount);
        TaskCompletionSource bothStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.WindowHost.GetRepositoryAsync(Folder, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (started.Signal())
            {
                bothStarted.SetResult();
            }

            return BuildLanguageReportAsync(bothStarted.Task, channel.Token);
        });
        channel.StartServer();

        Task<RepositoryInfo> ukrainian = GetRepositoryAsync(channel, Ukrainian, Folder);
        Task<RepositoryInfo> english = GetRepositoryAsync(channel, "pl-PL", Folder);
        RepositoryInfo ukrainianReport = await ukrainian;
        RepositoryInfo englishReport = await english;

        Assert.Equal(Ukrainian, ukrainianReport.Name);
        Assert.Equal(English, englishReport.Name);
    }

    [Theory(DisplayName = "Помилка приходить мовою запиту; невідома чи відсутня мова — англійська")]
    [InlineData("""{"Method":"StartLogin","Language":"uk"}""", UkrainianRefusal)]
    [InlineData("""{"Method":"StartLogin","Language":"en"}""", EnglishRefusal)]
    [InlineData("""{"Method":"StartLogin","Language":"no-such-language"}""", EnglishRefusal)]
    [InlineData("""{"Method":"StartLogin"}""", EnglishRefusal)]
    public async Task RunAsync_WhenRequestIsRefused(string line, string expected)
    {
        await using TestChannel channel = new();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");
        channel.StartServer();

        ChannelResponse? response = await channel.SendRawAsync(line, channel.Token);

        Assert.Equal(expected, response?.Error?.Message);
    }

    private static async Task<RepositoryInfo> GetRepositoryAsync(TestChannel channel, string language, string folder)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        return await channel.WindowClient.GetRepositoryAsync(folder, channel.Token);
    }

    private static async ValueTask<RepositoryInfo> BuildLanguageReportAsync(Task ready, CancellationToken cancellationToken)
    {
        await ready.WaitAsync(cancellationToken);

        return new RepositoryInfo { Name = CultureInfo.CurrentUICulture.Name, Folder = string.Empty };
    }
}
