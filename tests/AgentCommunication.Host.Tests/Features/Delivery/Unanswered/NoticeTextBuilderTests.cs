using System.Globalization;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class NoticeTextBuilderTests : IDisposable
{
    private readonly IReachableChats _reachableChats = Substitute.For<IReachableChats>();
    private readonly CultureInfo _previousCulture = CultureInfo.CurrentUICulture;

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previousCulture;
    }

    [Theory(DisplayName = "Текст називає ймовірну причину: немає чату, чат зайнятий або задача чекає іншу людину")]
    [InlineData(MessageAddressee.None, 0, "⏳ Задачу ще ніхто не взяв: на комп'ютері немає")]
    [InlineData(MessageAddressee.Owner, 0, "⏳ Задачу ще ніхто не взяв: на комп'ютері немає")]
    [InlineData(MessageAddressee.None, 1, "⏳ Задачу ще ніхто не підтвердив")]
    [InlineData(MessageAddressee.Owner, 1, "⏳ Задачу ще ніхто не підтвердив")]
    [InlineData(MessageAddressee.Other, 0, "⏳ На задачу ще ніхто не відповів. Перевірте ім'я після #task")]
    [InlineData(MessageAddressee.Other, 1, "⏳ На задачу ще ніхто не відповів. Перевірте ім'я після #task")]
    public void BuildText_WhenReasonDiffers(MessageAddressee addressee, int chatCount, string expectedStart)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");

        string text = BuildText(addressee, chatCount);

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Ті самі три тексти англійською")]
    [InlineData(MessageAddressee.None, 0, "⏳ Nobody has taken this task yet")]
    [InlineData(MessageAddressee.Owner, 1, "⏳ Nobody has confirmed this task yet")]
    [InlineData(MessageAddressee.Other, 0, "⏳ Nobody has answered this task yet. Check the name after #task")]
    public void BuildText_WhenLanguageIsEnglish(MessageAddressee addressee, int chatCount, string expectedStart)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

        string text = BuildText(addressee, chatCount);

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
    }

    private string BuildText(MessageAddressee addressee, int chatCount)
    {
        _reachableChats.CountChats(FakeGroup.GroupId).Returns(chatCount);
        FakeGroup group = new(TimeProvider.System);
        GroupMessage task = group.AddMessage(FakeGroup.OwnerId, "#task") with { Addressee = addressee };
        NoticeTextBuilder builder = new(_reachableChats);
        return builder.BuildText(task);
    }
}
