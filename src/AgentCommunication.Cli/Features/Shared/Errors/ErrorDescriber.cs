using AgentCommunication.Cli.Features.Shared.ForeignText;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Shared.Errors;

internal sealed class ErrorDescriber : IErrorDescriber
{
    private readonly ITextSanitizer _sanitizer;

    public ErrorDescriber(ITextSanitizer sanitizer)
    {
        _sanitizer = sanitizer;
    }

    public string Describe(Exception exception)
    {
        return exception switch
        {
            DomainException { Code: ErrorCode.DeliveryUnknown } => Texts.DeliveryUnknown,
            DomainException => _sanitizer.RemoveControlCharacters(exception.Message),
            OperationCanceledException => Texts.Cancelled,
            _ => DescribeInternalError(exception),
        };
    }

    // Лише назва типу: текст неочікуваного винятку може містити шляхи чи чужі дані.
    private static string DescribeInternalError(Exception exception)
    {
        string typeName = exception.GetType().Name;

        return Texts.Format(Texts.InternalError, typeName);
    }
}
