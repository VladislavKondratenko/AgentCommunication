namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Розміри зображення в пікселях.</summary>
internal sealed record class ImageSize
{
    public required long LongerSide { get; init; }
    public required long ShorterSide { get; init; }

    /// <summary>Нульова сторона — DomainException з InvalidInput.</summary>
    public static ImageSize BuildFromSides(long width, long height)
    {
        return width == 0 || height == 0
            ? throw DamagedImage.BuildException()
            : new() { LongerSide = Math.Max(width, height), ShorterSide = Math.Min(width, height) };
    }
}
