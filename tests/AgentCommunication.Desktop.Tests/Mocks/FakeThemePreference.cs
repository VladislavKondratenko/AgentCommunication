using AgentCommunication.Desktop.Features.Shared.Themes;

namespace AgentCommunication.Desktop.Tests.Mocks;

/// <summary>Вибір теми в пам'яті: тест не чіпає теки даних людини.</summary>
internal sealed class FakeThemePreference : IThemePreference
{
    public ThemeChoice Choice { get; private set; } = ThemeChoice.System;

    public Exception? Failure { get; set; }

    public ValueTask UpdateAsync(ThemeChoice choice, CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            return ValueTask.FromException(Failure);
        }

        Choice = choice;
        return ValueTask.CompletedTask;
    }
}
