namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>CRC-32 блока PNG. Рахується лише для власного короткого EXIF, тож таблиця для швидкості не потрібна.</summary>
internal static class PngChecksum
{
    private const uint ReversedPolynomial = 0xEDB88320;
    private const int BitsInByte = 8;

    public static uint ComputeChecksum(ReadOnlySpan<byte> content)
    {
        uint checksum = uint.MaxValue;
        foreach (byte value in content)
        {
            checksum ^= value;
            for (int bit = 0; bit < BitsInByte; bit++)
            {
                uint divisor = uint.IsOddInteger(checksum) ? ReversedPolynomial : 0;
                checksum = (checksum >> 1) ^ divisor;
            }
        }

        return ~checksum;
    }
}
