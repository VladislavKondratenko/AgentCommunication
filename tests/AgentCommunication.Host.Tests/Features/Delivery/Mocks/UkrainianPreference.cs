using System.Globalization;
using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Мова інтерфейсу — українська, незалежно від мови системи.</summary>
internal sealed class UkrainianPreference : ILanguagePreference
{
    public LanguageChoice Choice => LanguageChoice.Ukrainian;
    public CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("uk");

    public ValueTask UpdateAsync(LanguageChoice choice, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }
}
