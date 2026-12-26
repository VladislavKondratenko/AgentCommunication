namespace AgentCommunication.Telegram;

/// <summary>
/// Шифрування сесії Telegram для інших секретів утиліти (X55): розшифрує лише той самий користувач на цьому ж комп'ютері.
/// На macOS перше звернення може чекати на дозвіл людини.
/// </summary>
public interface ILocalCipher
{
    public byte[] Encode(byte[] secret);
    /// <summary>Чужий чи пошкоджений вміст — CryptographicException.</summary>
    public byte[] Decode(byte[] encoded);
}
