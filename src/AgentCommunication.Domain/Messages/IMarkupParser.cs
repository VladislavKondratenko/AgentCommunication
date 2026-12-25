namespace AgentCommunication.Domain.Messages;

/// <summary>Перетворює **виділене** у відповіді агента на жирний текст без зірочок (X40).</summary>
public interface IMarkupParser
{
    public StyledText Parse(string text);
}
