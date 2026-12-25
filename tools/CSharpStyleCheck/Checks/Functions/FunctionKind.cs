namespace CSharpStyleCheck.Checks.Functions;

internal enum FunctionKind
{
    None = 0,
    Method = 1,
    Constructor = 2,
    LocalFunction = 3,
    Accessor = 4,
    Lambda = 5,
}
