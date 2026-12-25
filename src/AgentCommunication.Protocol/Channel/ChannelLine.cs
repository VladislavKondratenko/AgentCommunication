using System.Text.Json;

namespace AgentCommunication.Protocol.Channel;

/// <summary>Одне повідомлення каналу — один рядок JSON.</summary>
internal static class ChannelLine
{
    private const byte LineEnd = (byte)'\n';
    private const int BufferSize = 4096;

    public static byte[] Build<T>(T message)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(message, ChannelJson.Options);

        return [.. json, LineEnd];
    }

    /// <exception cref="InvalidDataException">Рядок довший за межу.</exception>
    /// <exception cref="EndOfStreamException">Зв'язок закрито до кінця рядка.</exception>
    public static async ValueTask<byte[]> ReadAsync(Stream stream, int maximumBytes, CancellationToken cancellationToken)
    {
        using MemoryStream line = new();
        byte[] buffer = new byte[BufferSize];
        int lineEndIndex = -1;

        while (lineEndIndex < 0)
        {
            int readCount = await stream.ReadAsync(buffer, cancellationToken);
            if (readCount == 0)
            {
                throw new EndOfStreamException();
            }

            lineEndIndex = Array.IndexOf(buffer, LineEnd, 0, readCount);
            int partLength = lineEndIndex < 0 ? readCount : lineEndIndex;
            if (line.Length + partLength > maximumBytes)
            {
                throw new InvalidDataException();
            }

            line.Write(buffer, 0, partLength);
        }

        return line.ToArray();
    }
}
