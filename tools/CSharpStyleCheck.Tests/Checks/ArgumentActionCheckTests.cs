using Xunit;
using CSharpStyleCheck.Checks.Arguments;
using CSharpStyleCheck.Tests.Support;

namespace CSharpStyleCheck.Tests.Checks;

public sealed class ArgumentActionCheckTests
{
    [Theory(DisplayName = "Дозволені форми аргументів не дають знахідок")]
    [InlineData("Foo(order.Id, rows[index], rows[index + 1], count + 1, index == last);")]
    [InlineData("Foo(-1, nameof(order), typeof(int), default, this, (long)count, string.Empty);")]
    [InlineData("Foo(start.AddMinutes(setup), PeriodEnd(options), order.Lines.Count());")]
    [InlineData("Foo(new Order(id, name), new(id), [], [first, second]);")]
    [InlineData("Foo(out int total, ref count, out _);")]
    [InlineData("Foo(item => item.IsActive, (left, right) => left + right);")]
    [InlineData("rows.Where(row => row.IsActive).Select(row => row.Id);")]
    [InlineData("builder.HasKey(item => new { item.SupplierId, item.MaterialId });")]
    [InlineData("builder.HasIndex(item => new { item.Code, item.Name }).IsUnique();")]
    [InlineData("Foo(Bar, name: order.Id, count: total + 1);")]
    [InlineData("Foo(items[^1], items[..index], !isReady, -count, order?.Id, (int)total, first | second);")]
    [InlineData("Foo((first, second), new int[count]);")]
    [InlineData("""Log($"{periodEnd:O} {order.Number} {PeriodEnd(options):O} {rows.Count - 1}");""")]
    public void Check_AllowsSimpleValuesAndSingleActions(string body)
    {
        string result = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(string.Empty, result);
    }

    [Theory(DisplayName = "Дві дії й більше в аргументі дають знахідку на рядку аргументу")]
    [InlineData("names.AddRange(stems.Select(stem => stem.Name));", "S22:1")]
    [InlineData("Assert.True(map.TryGet((a, b), out _));", "S22:1")]
    [InlineData("Assert.True(map.TryGet(Key(a), out _));", "S22:1")]
    [InlineData("Foo(rows.Where(row => row.IsActive).Select(row => row.Id));", "S22:1")]
    [InlineData("Foo(text.Trim().ToUpper());", "S22:1")]
    [InlineData("Foo(Compute(a) + 1);", "S22:1")]
    [InlineData("Foo(a + b + c);", "S22:1")]
    [InlineData("Foo(isReady ? first : second, first ?? second, a && b);", "S22:1,S22:1,S22:1")]
    [InlineData("Foo(item is { Id: 1 }, item is not null);", "S22:1,S22:1")]
    [InlineData("Foo(state switch { 1 => first, _ => second });", "S22:1")]
    [InlineData("Foo(new Order { Id = 1 }, new { Id = 1 }, new int[] { 1 });", "S22:1,S22:1,S22:1")]
    [InlineData("Foo(await GetAsync());", "S22:1")]
    [InlineData("Foo(Bar(Baz(x) + 1));", "S22:1,S22:1")]
    [InlineData("Foo(Bar(item => item));", "S22:1")]
    [InlineData("Foo(new Order(id, GetName()), Bar(new Order(id)));", "S22:1,S22:1")]
    [InlineData("var order = new Order(a + b + c);", "S22:1")]
    [InlineData("Foo(rows[GetIndex(a) + 1]);", "S22:1")]
    public void Check_ReportsMoreThanOneAction(string body, string expected)
    {
        string result = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(expected, result);
    }

    [Theory(DisplayName = "Підстановка рядка: проста чи одна дія дозволені, дві й більше — знахідка")]
    [InlineData("""Log($"{Compute(a) + 1}");""", "S22:1")]
    [InlineData("""Log($"{(flag ? first : second)}");""", "S22:1")]
    [InlineData("""Log($"{rows.Where(row => row.IsActive).Count()}");""", "S22:1")]
    [InlineData("""Log($"{order.Number} {PeriodEnd(options):O}");""", "")]
    public void Check_InspectsInterpolationHoles(string body, string expected)
    {
        string result = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal(expected, result);
    }

    [Fact(DisplayName = "Знахідка стоїть на рядку самого аргументу, а не початку виклику")]
    public void Check_ReportsLineOfArgument()
    {
        string body = """
            Foo(
                first,
                Bar(a) + 1);
            """;

        string result = CheckRunner.Format(new ArgumentActionCheck(), SampleSource.BuildMethodSource(body));

        Assert.Equal("S22:3", result);
    }

    [Fact(DisplayName = "Аргументи індексатора й атрибутів не перевіряються")]
    public void Check_SkipsIndexersAndAttributes()
    {
        string source = SampleSource.BuildClassSource("[Obsolete(Message + Suffix)] int Read() => rows[Compute(a) + 1];");

        string result = CheckRunner.Format(new ArgumentActionCheck(), source);

        Assert.Equal(string.Empty, result);
    }
}
