using Xunit;
using CSharpStyleCheck.Checks.Arguments;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class LambdaBodyExemptionTests
{
    private const string NestedQueryBody = "orders.Where(order => Has(order.Statuses.Where(status => status.IsActive).Any()));";
    private const string BlockBuilderBody = "services.AddOptions(options => { options.Use(Build(a) + 1); });";

    [Theory(DisplayName = "У файлах-винятках S22 не перевіряється всередині тіл лямбд")]
    [InlineData("src/Sample.Data/Repositories/OrderQueries.cs")]
    [InlineData("src/Sample.Data/Repositories/Orders/OrderReader.cs")]
    [InlineData("src/Sample.Data/OrderRepository.cs")]
    [InlineData("src/Sample.Data/OrderBulkRepository.cs")]
    [InlineData("src/Sample.Data/Configurations/OrderConfiguration.cs")]
    [InlineData("src/Sample.Api/Registrations.cs")]
    [InlineData("src/Sample.Api/Program.cs")]
    [InlineData("src/Sample.Data/ServiceCollectionExtensions.cs")]
    [InlineData("Extensions.cs")]
    [InlineData("src\\Sample.Data\\Repositories\\OrderQueries.cs")]
    public void Check_SkipsLambdaBodies_InExemptFiles(string path)
    {
        string nested = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(NestedQueryBody), path);
        string block = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(BlockBuilderBody), path);

        Assert.Equal(string.Empty, nested);
        Assert.Equal(string.Empty, block);
    }

    [Theory(DisplayName = "Той самий код в іншому файлі ловиться")]
    [InlineData("src/Sample.Data/OrderService.cs")]
    [InlineData("src/Sample.Data/Repository.cs.txt")]
    [InlineData("src/Sample.Data/RepositoriesHelper.cs")]
    [InlineData("src/Sample.Data/MyProgram.cs")]
    [InlineData("Sample.cs")]
    public void Check_ReportsLambdaBodies_InOtherFiles(string path)
    {
        string nested = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(NestedQueryBody), path);
        string block = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(BlockBuilderBody), path);

        Assert.Equal("S22:1", nested);
        Assert.Equal("S22:1", block);
    }

    [Fact(DisplayName = "У файлі-винятку аргументи поза тілом лямбди все одно перевіряються")]
    public void Check_ReportsArgumentsOutsideLambdaBodies_InExemptFiles()
    {
        string body = "rows.AddRange(stems.Select(stem => stem.Name));";

        string result = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(body), "Registrations.cs");

        Assert.Equal("S22:1", result);
    }
}
