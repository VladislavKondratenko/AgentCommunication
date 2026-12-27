using TL;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Власник акаунта, що увійшов; такої людини не існує.</summary>
internal static class OwnerSamples
{
    public const long Id = 501;
    public const string MainUsername = "olena_dev";
    public const string SecondUsername = "petrenko";
    public const string DisabledUsername = "old_name";

    public static User BuildOwner()
    {
        Username main = new() { username = MainUsername, flags = Username.Flags.active };
        Username second = new() { username = SecondUsername, flags = Username.Flags.active };
        Username disabled = new() { username = DisabledUsername };
        return new() { id = Id, first_name = "Olena", usernames = [main, second, disabled] };
    }
}
