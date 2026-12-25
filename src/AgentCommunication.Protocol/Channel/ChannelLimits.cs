namespace AgentCommunication.Protocol.Channel;

internal static class ChannelLimits
{
    public const int MaximumRequestBytes = 1024 * 1024;
    // Відповідь пише довірений процес, але списки заявок і повідомлень бувають значно більші за запит.
    public const int MaximumResponseBytes = 16 * 1024 * 1024;
}
