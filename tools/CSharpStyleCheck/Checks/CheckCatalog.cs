using CSharpStyleCheck.Checks.Arguments;

namespace CSharpStyleCheck.Checks;

/// <summary>Перелік усіх перевірок інструмента; нова перевірка додається тут.</summary>
internal static class CheckCatalog
{
    public static IReadOnlyList<IStyleCheck> ListAll()
    {
        return
        [
            new ShortNameCheck(),
            new MethodVerbCheck(),
            new ArgumentActionCheck(),
            new LogicalSectionCheck(),
            new MethodLengthCheck(),
            new NestingDepthCheck(),
            new ParameterCountCheck(),
            new VarKeywordCheck(),
        ];
    }
}
