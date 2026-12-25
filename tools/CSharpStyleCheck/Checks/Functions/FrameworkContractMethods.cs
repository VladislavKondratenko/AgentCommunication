using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks.Functions;

/// <summary>
/// Реалізації методів зовнішнього інтерфейсу фреймворку (`ILogger.Log`, `IAsyncActionFilter.OnActionExecutionAsync`): назву й параметри задає фреймворк, тож C1 і
/// S13 їх не перевіряють. Метод рахується реалізацією, якщо тип прямо називає інтерфейс у списку базових типів (неявна
/// реалізація) або метод реалізовано явно (`void ILogger.Log(...)`).
/// </summary>
internal static class FrameworkContractMethods
{
    private static readonly Dictionary<string, HashSet<string>> MethodsByInterface = new(StringComparer.Ordinal)
    {
        ["ILogger"] = ["Log", "IsEnabled", "BeginScope"],
        ["IAsyncActionFilter"] = ["OnActionExecutionAsync"],
        ["IServiceMethodProvider"] = ["OnServiceMethodDiscovery"],
    };

    public static bool IsImplementation(SyntaxNode node)
    {
        if (node is not MethodDeclarationSyntax method || method.Parent is not TypeDeclarationSyntax type)
        {
            return false;
        }

        string methodName = method.Identifier.Text;
        if (method.ExplicitInterfaceSpecifier is not null)
        {
            string explicitInterface = ExtractName(method.ExplicitInterfaceSpecifier.Name);
            return IsDeclared(explicitInterface, methodName);
        }

        IEnumerable<BaseTypeSyntax> baseTypes = type.BaseList?.Types ?? Enumerable.Empty<BaseTypeSyntax>();
        return baseTypes.Any(baseType => IsDeclared(ExtractName(baseType.Type), methodName));
    }

    private static bool IsDeclared(string interfaceName, string methodName)
    {
        return MethodsByInterface.TryGetValue(interfaceName, out HashSet<string>? methods) && methods.Contains(methodName);
    }

    private static string ExtractName(TypeSyntax type)
    {
        TypeSyntax simpleType = type is QualifiedNameSyntax qualified ? qualified.Right : type;
        return simpleType is SimpleNameSyntax simple ? simple.Identifier.Text : string.Empty;
    }
}
