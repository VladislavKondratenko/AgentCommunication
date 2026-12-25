using System.Globalization;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Shared.Arguments;

internal sealed class MessageIdParser : IMessageIdParser
{
    private const long MinimumId = 1;

    public long Parse(string text)
    {
        bool isNumber = long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long id);

        if (isNumber && id >= MinimumId)
        {
            return id;
        }

        string message = Texts.Format(Texts.IdInvalid, text);
        throw new DomainException(ErrorCode.InvalidInput, message);
    }
}
