using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Domain.Tests.Messages;

public sealed class TaskMessageParserTests
{
    private const long MessageId = 10;

    private readonly TaskMessageParser _parser = new();

    [Theory(DisplayName = "Повідомлення з тегом на початку — задача")]
    [InlineData("#задача полагодити вхід", "полагодити вхід")]
    [InlineData("#task fix the login", "fix the login")]
    [InlineData("#Task: полагодити вхід", "полагодити вхід")]
    [InlineData("  #ЗАДАЧА:\r\nперший\nдругий ", "перший\nдругий")]
    public void Parse_WhenTextIsTask(string text, string expected)
    {
        GroupMessage message = GroupMessageFactory.BuildMessage(MessageId, text);

        TaskMessage? task = _parser.Parse(message);

        Assert.NotNull(task);
        Assert.Equal(expected, task.Text);
        Assert.Same(message, task.Source);
    }

    [Theory(DisplayName = "Позначка агента, порожній текст, інший тег чи звичайна розмова — не задача")]
    [InlineData("🤖 #задача полагодити вхід")]
    [InlineData("#задача")]
    [InlineData("#задача : ")]
    [InlineData("#задача2 інше")]
    [InlineData("🤖 #task fix the login")]
    [InlineData("#task")]
    [InlineData("#tasks інше")]
    [InlineData("#task_old інше")]
    [InlineData("#задача_стара інше")]
    [InlineData("бачив #задача вчора")]
    [InlineData("")]
    public void Parse_WhenTextIsNotTask(string text)
    {
        GroupMessage message = GroupMessageFactory.BuildMessage(MessageId, text);

        TaskMessage? task = _parser.Parse(message);

        Assert.Null(task);
    }
}
