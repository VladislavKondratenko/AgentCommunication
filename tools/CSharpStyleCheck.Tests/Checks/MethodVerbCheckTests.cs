using Xunit;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class MethodVerbCheckTests
{
    [Theory(DisplayName = "Методи без дієслова на початку ловляться")]
    [InlineData("void Orders() { }", "C1:1")]
    [InlineData("void Process() { }", "C1:1")]
    [InlineData("void Handle() { }", "C1:1")]
    [InlineData("void order() { }", "C1:1")]
    [InlineData("int Calculation() => 1;", "C1:1")]
    [InlineData("static int _hidden() => 1;", "C1:1")]
    [InlineData("void Run() { void Local() { } }", "")]
    public void Check_ReportsMethodsWithoutVerb(string members, string expected)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(expected, result);
    }

    [Theory(DisplayName = "Методи з дієсловом зі списку й винятки не ловляться")]
    [InlineData("void LoadOrders() { }")]
    [InlineData("bool IsActive() => true;")]
    [InlineData("bool HasValue() => true;")]
    [InlineData("bool TryParse() => true;")]
    [InlineData("void Draw() { }")]
    [InlineData("ValueTask LoadAsync() => default;")]
    [InlineData("int GetOrCreate() => 1;")]
    [InlineData("void Estimate_WhenMaterialsLate() { }")]
    [InlineData("void Register() { }")]
    [InlineData("void Dispose() { }")]
    [InlineData("public override string ToString() => string.Empty;")]
    [InlineData("static void Main() { }")]
    [InlineData("[Fact] void Order_WhenLate() { }")]
    [InlineData("""[Fact(DisplayName = "x")] void Order_WhenLate() { }""")]
    [InlineData("[Theory] void Scheduling_Cases() { }")]
    [InlineData("[Xunit.Fact] void Anything() { }")]
    [InlineData("void IDisposable.Release() { }")]
    [InlineData("public static Sample operator +(Sample left, Sample right) => left;")]
    [InlineData("Sample() { }")]
    public void Check_AllowsVerbsAndExemptMethods(string members)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), SampleSource.BuildClassSource(members));

        Assert.Equal(string.Empty, result);
    }

    [Theory(DisplayName = "InitializeAsync фікстури з контрактом xUnit IAsyncLifetime не ловиться")]
    [InlineData("class Fixture : IAsyncLifetime { public Task InitializeAsync() => Task.CompletedTask; }")]
    [InlineData("class Fixture : Xunit.IAsyncLifetime { public Task InitializeAsync() => Task.CompletedTask; }")]
    public void Check_AllowsAsyncLifetimeContract(string source)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), source);

        Assert.Equal(string.Empty, result);
    }

    [Theory(DisplayName = "Методи контрактів обробників (Handle, HandleAsync) не ловляться — ні в інтерфейсі, ні в реалізації")]
    [InlineData("interface IEventHandler<T> { void Handle(T value); }")]
    [InlineData("class Handler : IEventHandler<int> { public void Handle(int value) { } }")]
    [InlineData("interface ICommandHandler<T> { ValueTask HandleAsync(T value); }")]
    [InlineData("class Handler : ICommandHandler<int> { public ValueTask HandleAsync(int value) => default; }")]
    [InlineData("class Handler : Tools.ICommandHandler<int> { public ValueTask HandleAsync(int value) => default; }")]
    public void Check_AllowsHandlerContracts(string source)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), source);

        Assert.Equal(string.Empty, result);
    }

    [Theory(DisplayName = "Назва контракту обробника не переноситься на інший інтерфейс чи інший метод")]
    [InlineData("class Handler : IEventHandler<int> { public ValueTask HandleAsync(int value) => default; }", "C1:1")]
    [InlineData("class Handler : ICommandHandler<int> { public void Handle(int value) { } }", "C1:1")]
    [InlineData("class Handler : IOtherHandler<int> { public void Handle(int value) { } }", "C1:1")]
    public void Check_ReportsForeignHandlerNames(string source, string expected)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), source);

        Assert.Equal(expected, result);
    }

    [Theory(DisplayName = "Реалізація ILogger.Log чи IAsyncActionFilter (неявна чи явна) не ловиться, а метод Log без інтерфейсу — ловиться")]
    [InlineData("class Logger : ILogger { public void Log<T>(int level, T state) { } }", "")]
    [InlineData("class Logger : Microsoft.Extensions.Logging.ILogger { public void Log<T>(int level, T state) { } }", "")]
    [InlineData("class Logger : ILogger { void ILogger.Log<T>(int level, T state) { } }", "")]
    [InlineData("class Logger { public void Log(string text) { } }", "C1:1")]
    [InlineData("class Guard : IAsyncActionFilter { public Task OnActionExecutionAsync(int context, int next) { } }", "")]
    public void Check_AllowsFrameworkContracts(string source, string expected)
    {
        string result = CheckRunner.Format(new MethodVerbCheck(), source);

        Assert.Equal(expected, result);
    }
}
