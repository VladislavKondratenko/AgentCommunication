namespace AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;

/// <summary>EXIF без заголовка JPEG — таким він лежить у PNG і WebP.</summary>
internal static class TiffExample
{
    /// <summary>Лише поворот — те, що лишається після чищення.</summary>
    public static byte[] BuildMinimal(byte rotation)
    {
        return
        [
            .. "MM\0*"u8, 0, 0, 0, 8,
            0, 1,
            0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, rotation, 0, 0,
            0, 0, 0, 0,
        ];
    }

    /// <summary>Поворот і дописаний за каталогом секрет.</summary>
    public static byte[] BuildWithSecret(byte rotation)
    {
        return [.. BuildMinimal(rotation), .. "GPS 50.4501"u8];
    }
}
