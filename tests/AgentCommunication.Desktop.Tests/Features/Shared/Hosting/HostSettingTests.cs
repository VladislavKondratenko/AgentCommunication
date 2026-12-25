using AgentCommunication.Desktop.Features.Shared.Hosting;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Hosting;

public sealed class HostSettingTests
{
    private const int Initial = 50;
    private const int First = 55;
    private const int Second = 60;

    [Fact(DisplayName = "Зміни під час збереження не губляться: зберігається останнє значення")]
    public void Value_WhenChangedDuringSave_SavesLast()
    {
        List<int> savedValues = [];
        TaskCompletionSource<bool> firstSave = new();
        HostSetting<int>? setting = null;
        setting = new(Initial, SaveAsync);

        setting.Value = First;
        setting.Value = Second;
        setting.Apply(Initial);
        int shownDuringSave = setting.Value;
        firstSave.SetResult(true);

        Assert.Equal(Second, shownDuringSave);
        Assert.Equal([First, Second], savedValues);
        Assert.Equal(Second, setting.Value);

        async ValueTask<bool> SaveAsync(int value, CancellationToken cancellationToken)
        {
            savedValues.Add(value);
            bool isSaved = value != First || await firstSave.Task;
            setting?.Apply(value);
            return isSaved;
        }
    }

    [Fact(DisplayName = "Не збереглося: екран повертає попереднє значення")]
    public void Value_WhenSaveFails_Returns()
    {
        HostSetting<int> setting = new(Initial, (_, _) => ValueTask.FromResult(false));

        setting.Value = First;

        Assert.Equal(Initial, setting.Value);
    }
}
