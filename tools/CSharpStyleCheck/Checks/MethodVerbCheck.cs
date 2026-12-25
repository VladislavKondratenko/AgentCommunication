using CSharpStyleCheck.Checks.Functions;
using CSharpStyleCheck.Checks.Names;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks;

/// <summary>
/// C1: назва методу починається з дієслова зі списку; override, явні реалізації, `Main`, тести, методи контрактів
/// обробників (`IEventHandler.Handle`, `ICommandHandler.HandleAsync`), колбеки `On*` спостерігачів (`*Observer`,
/// `*Listener`), `InitializeAsync` контракту xUnit `IAsyncLifetime` і реалізації інтерфейсів фреймворку (`ILogger.Log`)
/// пропущено.
/// </summary>
internal sealed class MethodVerbCheck : IStyleCheck
{
    private const string Rule = "C1";
    private const string EntryPointName = "Main";
    private const string ObserverCallbackPrefix = "On";
    private const string ObserverTypeSuffix = "Observer";
    private const string ListenerTypeSuffix = "Listener";
    private const string AsyncLifetimeInterfaceName = "IAsyncLifetime";

    // Тест — атрибут xUnit або власний на його основі (`[DatabaseAuditFact]`): назва закінчується на Fact чи Theory.
    private static readonly string[] TestAttributeSuffixes = ["Fact", "Theory"];
    private const string AttributeSuffix = "Attribute";
    private static readonly HashSet<string> AsyncLifetimeMethodNames = ["InitializeAsync", "DisposeAsync"];

    // Узагальнений інтерфейс обробника → назва його єдиного методу: назву задає контракт, а не автор реалізації.
    private static readonly Dictionary<string, string> HandlerMethodByInterface = new(StringComparer.Ordinal)
    {
        ["IEventHandler"] = "Handle",
        ["ICommandHandler"] = "HandleAsync",
    };

    public IEnumerable<Finding> Check(SourceFile file)
    {
        IEnumerable<MethodDeclarationSyntax> methods = file.Root.DescendantNodes().OfType<MethodDeclarationSyntax>();
        foreach (MethodDeclarationSyntax method in methods)
        {
            string firstWord = NameWords.ExtractFirstWord(method.Identifier.Text);
            if (firstWord.Length == 0 || AllowedVerbs.Contains(firstWord) || IsExempt(method))
            {
                continue;
            }

            string message = $"назва методу `{method.Identifier.Text}` не починається з дієслова";
            yield return file.CreateFinding(method.Identifier, Rule, message);
        }
    }

    private static bool IsExempt(MethodDeclarationSyntax method)
    {
        bool isEntryPoint = method.Identifier.Text == EntryPointName;
        bool isExplicitImplementation = method.ExplicitInterfaceSpecifier is not null;
        bool isOverride = method.Modifiers.Any(SyntaxKind.OverrideKeyword);
        bool isHandler = IsHandlerContract(method);
        bool isObserverCallback = IsObserverCallback(method);
        bool isAsyncLifetime = IsAsyncLifetimeContract(method);
        bool isFrameworkContract = FrameworkContractMethods.IsImplementation(method);
        bool isContract = isHandler || isObserverCallback || isAsyncLifetime || isFrameworkContract;

        return isEntryPoint || isExplicitImplementation || isOverride || isContract || HasTestAttribute(method);
    }

    // Виняток C1: колбек спостерігача — `On*` у типі `*Observer` / `*Listener` або в типі, що прямо реалізує такий
    // інтерфейс (`IImportProgressObserver.OnRowImported`, `IOperationHistoryListener.OnReplaced`).
    private static bool IsObserverCallback(MethodDeclarationSyntax method)
    {
        string firstWord = NameWords.ExtractFirstWord(method.Identifier.Text);
        if (firstWord != ObserverCallbackPrefix || method.Parent is not TypeDeclarationSyntax type)
        {
            return false;
        }

        IEnumerable<BaseTypeSyntax> baseTypes = type.BaseList?.Types ?? Enumerable.Empty<BaseTypeSyntax>();
        bool isObserverType = IsObserverName(type.Identifier.Text);
        return isObserverType || baseTypes.Any(IsObserverInterface);
    }

    private static bool IsObserverInterface(BaseTypeSyntax baseType)
    {
        TypeSyntax typeName = baseType.Type is QualifiedNameSyntax qualified ? qualified.Right : baseType.Type;
        return typeName is SimpleNameSyntax simple && IsObserverName(simple.Identifier.Text);
    }

    private static bool IsObserverName(string typeName)
    {
        bool isObserver = typeName.EndsWith(ObserverTypeSuffix, StringComparison.Ordinal);
        bool isListener = typeName.EndsWith(ListenerTypeSuffix, StringComparison.Ordinal);
        return isObserver || isListener;
    }

    // Виняток C1: `InitializeAsync` / `DisposeAsync` — контракт xUnit `IAsyncLifetime` у фікстурах тестів.
    private static bool IsAsyncLifetimeContract(MethodDeclarationSyntax method)
    {
        if (!AsyncLifetimeMethodNames.Contains(method.Identifier.Text) || method.Parent is not TypeDeclarationSyntax type)
        {
            return false;
        }

        IEnumerable<BaseTypeSyntax> baseTypes = type.BaseList?.Types ?? Enumerable.Empty<BaseTypeSyntax>();
        return baseTypes.Any(IsAsyncLifetimeInterface);
    }

    private static bool IsAsyncLifetimeInterface(BaseTypeSyntax baseType)
    {
        TypeSyntax typeName = baseType.Type is QualifiedNameSyntax qualified ? qualified.Right : baseType.Type;
        return typeName is IdentifierNameSyntax identifier && identifier.Identifier.Text == AsyncLifetimeInterfaceName;
    }

    // Виняток C1: `Handle` / `HandleAsync` — контракти обробників `IEventHandler<T>` і `ICommandHandler<T>`
    // (сам інтерфейс і реалізації).
    private static bool IsHandlerContract(MethodDeclarationSyntax method)
    {
        if (method.Parent is not TypeDeclarationSyntax type)
        {
            return false;
        }

        string methodName = method.Identifier.Text;
        bool isContractDeclaration = IsHandlerMethod(type.Identifier.Text, methodName);
        IEnumerable<BaseTypeSyntax> baseTypes = type.BaseList?.Types ?? Enumerable.Empty<BaseTypeSyntax>();
        bool implementsContract = baseTypes.Any(baseType => IsHandlerInterface(baseType, methodName));
        return isContractDeclaration || implementsContract;
    }

    private static bool IsHandlerInterface(BaseTypeSyntax baseType, string methodName)
    {
        TypeSyntax typeName = baseType.Type is QualifiedNameSyntax qualified ? qualified.Right : baseType.Type;
        return typeName is GenericNameSyntax generic && IsHandlerMethod(generic.Identifier.Text, methodName);
    }

    private static bool IsHandlerMethod(string interfaceName, string methodName)
    {
        return HandlerMethodByInterface.TryGetValue(interfaceName, out string? declared) && declared == methodName;
    }

    private static bool HasTestAttribute(MethodDeclarationSyntax method)
    {
        IEnumerable<AttributeSyntax> attributes = method.AttributeLists.SelectMany(list => list.Attributes);
        return attributes.Any(IsTestAttribute);
    }

    private static bool IsTestAttribute(AttributeSyntax attribute)
    {
        string name = attribute.Name switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
            SimpleNameSyntax simple => simple.Identifier.Text,
            _ => string.Empty,
        };
        string shortName = name.EndsWith(AttributeSuffix, StringComparison.Ordinal) ? name[..^AttributeSuffix.Length] : name;
        return TestAttributeSuffixes.Any(suffix => shortName.EndsWith(suffix, StringComparison.Ordinal));
    }
}
