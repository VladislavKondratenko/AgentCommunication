using System.Text.RegularExpressions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

internal sealed partial class SessionIdValidator : ISessionIdValidator
{
    public void Validate(string sessionId)
    {
        // Ідентифікатор потрапляє в готові команди для оболонки, тож лише символи, які не треба брати в лапки.
        if (MatchSafeId().IsMatch(sessionId) is false)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.SessionIdInvalid);
        }
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_][A-Za-z0-9_-]*\z")]
    private static partial Regex MatchSafeId();
}
