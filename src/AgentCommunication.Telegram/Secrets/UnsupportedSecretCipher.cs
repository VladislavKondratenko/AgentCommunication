using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Secrets;

/// <summary>Інша система: краще явна відмова, ніж незашифрована сесія (X13, X19).</summary>
internal sealed class UnsupportedSecretCipher : ISecretCipher
{
    public byte[] Encode(byte[] secret) => throw CreateRefusal();
    public byte[] Decode(byte[] encoded) => throw CreateRefusal();

    private static DomainException CreateRefusal() => new(ErrorCode.Internal, Texts.PlatformNotSupported);
}
