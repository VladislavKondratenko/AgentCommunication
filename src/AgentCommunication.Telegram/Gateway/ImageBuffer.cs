namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Приймає байти зображення й обриває завантаження понад межу: заявлений розмір пише відправник, тож він може брехати.
/// </summary>
internal sealed class ImageBuffer : MemoryStream
{
    // Решта способів запису базового класу для похідного зводиться до цього методу.
    public override void Write(byte[] buffer, int offset, int count)
    {
        if (Position + count > ImageLimits.MaximumBytes)
        {
            throw ImageErrors.BuildTooLarge();
        }

        base.Write(buffer, offset, count);
    }
}
