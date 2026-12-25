using System.Globalization;
using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Desktop.Tests.Mocks;

/// <summary>Вибір мови в пам'яті: тест не чіпає теки даних людини.</summary>
internal sealed class FakeLanguagePreference : ILanguagePreference
{
    private const string UkrainianCode = "uk";
    private const string EnglishCode = "en";

    public LanguageChoice Choice { get; private set; } = LanguageChoice.Ukrainian;

    public CultureInfo Culture => new(LanguageCode);

    private string LanguageCode => Choice == LanguageChoice.English ? EnglishCode : UkrainianCode;

    public ValueTask UpdateAsync(LanguageChoice choice, CancellationToken cancellationToken)
    {
        Choice = choice;
        return ValueTask.CompletedTask;
    }
}
