namespace AgentCommunication.Domain.Messages;

/// <summary>Розпізнає задачу людини; повідомлення з позначкою агента задачею не буває (X11).</summary>
public interface ITaskMessageParser
{
    public TaskMessage? Parse(GroupMessage message);
}
