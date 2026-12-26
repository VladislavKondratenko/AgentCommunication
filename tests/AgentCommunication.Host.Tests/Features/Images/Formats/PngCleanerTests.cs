using System.Buffers.Binary;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Formats;

public sealed class PngCleanerTests
{
    private const int Side = 100;
    private const byte NoRotation = 1;
    private const byte Rotation = 6;

    [Fact(DisplayName = "Джерело схеми, текст запиту, EXIF, дата, невідомі блоки й дописане за IEND зникають")]
    public void BuildClean_WhenPngHasMetadata()
    {
        byte[] expected = PngExample.BuildPng(Side, Side);
        byte[] exif = TiffExample.BuildWithSecret(NoRotation);
        byte[] dirty = PngExample.BuildPng(
            Side,
            Side,
            PngExample.BuildChunk("tEXt", "mxfile\0<diagram/>"u8),
            PngExample.BuildChunk("zTXt", "excalidraw"u8),
            PngExample.BuildChunk("iTXt", "prompt"u8),
            PngExample.BuildChunk("tIME", "1234567"u8),
            PngExample.BuildChunk("prVt", "unknown"u8),
            PngExample.BuildChunk("eXIf", exif));
        byte[] content = [.. dirty, .. "trailer"u8];

        byte[] clean = Clean(content);

        Assert.Equal(expected, clean);
    }

    [Fact(DisplayName = "Кольори, прозорість, щільність і анімація лишаються байт у байт і в тому самому порядку")]
    public void BuildClean_WhenChunksAreNeeded()
    {
        string[] types =
        [
            "cICP", "iCCP", "sRGB", "gAMA", "cHRM", "sBIT", "PLTE", "tRNS", "bKGD", "pHYs", "acTL", "fcTL", "fdAT",
        ];
        IEnumerable<byte[]> chunks = types.Select(x => PngExample.BuildChunk(x, "value"u8));
        byte[] content = PngExample.BuildPng(Side, Side, chunks);

        byte[] clean = Clean(content);

        Assert.Equal(content, clean);
    }

    [Fact(DisplayName = "Від EXIF лишається тільки поворот, і повторне чищення нічого не змінює")]
    public void BuildClean_WhenPngIsRotated()
    {
        byte[] exif = PngExample.BuildChunk("eXIf", TiffExample.BuildWithSecret(Rotation));
        byte[] minimalExif = PngExample.BuildChunk("eXIf", TiffExample.BuildMinimal(Rotation));
        byte[] content = PngExample.BuildPng(Side, Side, exif);
        byte[] expected = PngExample.BuildPng(Side, Side, minimalExif);

        byte[] clean = Clean(content);
        byte[] repeated = Clean(clean);

        Assert.Equal(expected, clean);
        Assert.Equal(expected, repeated);
    }

    [Fact(DisplayName = "Контрольна сума збігається з відомою зі стандарту сумою IEND")]
    public void ComputeChecksum_WhenChunkIsEnd()
    {
        const uint expected = 0xAE426082;

        uint checksum = PngChecksum.ComputeChecksum("IEND"u8);

        Assert.Equal(expected, checksum);
    }

    [Fact(DisplayName = "PNG, обірваний будь-де, — відмова")]
    public void ReadChunks_WhenPngIsCut()
    {
        byte[] content = PngExample.BuildPng(Side, Side);

        for (int length = ImageFormats.PngSignature.Length; length < content.Length; length++)
        {
            byte[] cut = content[..length];
            AssertDamaged(cut);
        }
    }

    [Theory(DisplayName = "Довжина блока за межами файла — відмова")]
    [InlineData(uint.MaxValue)]
    [InlineData(int.MaxValue)]
    [InlineData(1000)]
    public void ReadChunks_WhenLengthIsWrong(uint length)
    {
        byte[] content = PngExample.BuildPng(Side, Side);
        BinaryPrimitives.WriteUInt32BigEndian(content.AsSpan(ImageFormats.PngSignature.Length), length);

        AssertDamaged(content);
    }

    [Fact(DisplayName = "Без IHDR на початку, без даних або з даними в IEND — відмова")]
    public void ReadSize_WhenStructureIsWrong()
    {
        byte[] header = PngExample.BuildChunk("IHDR", new byte[13]);
        byte[] data = PngExample.BuildChunk("IDAT", "pixels"u8);
        byte[] end = PngExample.BuildChunk("IEND", []);
        byte[] fullEnd = PngExample.BuildChunk("IEND", "secret"u8);

        AssertDamaged([.. ImageFormats.PngSignature, .. data, .. end]);
        AssertDamaged([.. ImageFormats.PngSignature, .. header, .. end]);
        AssertDamaged([.. ImageFormats.PngSignature, .. header, .. data, .. fullEnd]);
    }

    private static byte[] Clean(byte[] content)
    {
        IReadOnlyList<PngChunk> chunks = PngChunkReader.ReadChunks(content);
        ReadOnlyMemory<byte> clean = PngCleaner.BuildClean(chunks);
        return clean.ToArray();
    }

    private static void AssertDamaged(byte[] content)
    {
        DomainException exception = Assert.Throws<DomainException>(
            () => PngHeader.ReadSize(PngChunkReader.ReadChunks(content)));
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Images_Damaged, exception.Message);
    }
}
