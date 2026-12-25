namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Єдиний формат id групи, як у Bot API: супергрупа — «-100…», звичайна група — від'ємний id. Самі числа Telegram для
/// цих двох видів і для людей можуть збігтися, а білий список не має права сплутати чати.
/// </summary>
internal static class GroupIdFormat
{
    private const long SupergroupOffset = 1_000_000_000_000;

    public static long FormatSupergroupId(long channelId) => -(SupergroupOffset + channelId);
    public static long FormatBasicGroupId(long chatId) => -chatId;
    public static bool IsSupergroupId(long groupId) => groupId < -SupergroupOffset;
}
