using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class MessageEntityBuilderTests
{
    [Fact(DisplayName = "Жирний, курсив і цитата стають частинами Telegram з тими самими межами; цитата згортається")]
    public void BuildEntities_WhenTextIsStyled()
    {
        MessageSpan bold = new() { Offset = 3, Length = 5, Style = MessageStyle.Bold };
        MessageSpan quote = new() { Offset = 9, Length = 20, Style = MessageStyle.Quote };

        MessageSpan italic = new() { Offset = 30, Length = 4, Style = MessageStyle.Italic };

        MessageEntity[] entities = MessageEntityBuilder.BuildEntities([bold, quote, italic]) ?? [];

        MessageEntityBold boldEntity = Assert.IsType<MessageEntityBold>(entities[0]);
        MessageEntityBlockquote quoteEntity = Assert.IsType<MessageEntityBlockquote>(entities[1]);
        MessageEntityItalic italicEntity = Assert.IsType<MessageEntityItalic>(entities[2]);
        Assert.Equal((bold.Offset, bold.Length), (boldEntity.offset, boldEntity.length));
        Assert.Equal((quote.Offset, quote.Length), (quoteEntity.offset, quoteEntity.length));
        Assert.Equal((italic.Offset, italic.Length), (italicEntity.offset, italicEntity.length));
        Assert.Equal(MessageEntityBlockquote.Flags.collapsed, quoteEntity.flags);
    }

    [Fact(DisplayName = "Звичайний текст надсилається без частин")]
    public void BuildEntities_WhenTextIsPlain()
    {
        MessageEntity[]? entities = MessageEntityBuilder.BuildEntities([]);

        Assert.Null(entities);
    }
}
