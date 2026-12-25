namespace AgentCommunication.Desktop.Features.Login;

internal sealed class LoginEntrySelector : ILoginEntrySelector
{
    public event EventHandler? Changed;

    public LoginEntry Entry { get; private set; }

    public void Select(LoginEntry entry)
    {
        if (Entry == entry)
        {
            return;
        }

        Entry = entry;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Reset() => Select(LoginEntry.None);
}
