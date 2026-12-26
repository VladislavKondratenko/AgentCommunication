using System.Buffers.Binary;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Formats;

public sealed class WebpCleanerTests
{
    private const byte KeptFlags = 0x32;
    private const byte ExifFlag = 0x08;
    private const byte XmpFlag = 0x04;
    private const byte AllFlags = KeptFlags | ExifFlag | XmpFlag;
    private const byte NoRotation = 1;
    private const byte Rotation = 6;
    private const int SizeOffset = 4;

    private readonly byte[] _bitmap = WebpExample.BuildChunk("VP8L", WebpExample.Bitmap);

    [Fact(DisplayName = "EXIF, XMP, невідомі блоки й дописане за файлом зникають, а профіль, прозорість і анімація — ні")]
    public void BuildClean_WhenWebpHasMetadata()
    {
        byte[] profile = WebpExample.BuildChunk("ICCP", "profile"u8);
        byte[] animation = WebpExample.BuildChunk("ANIM", "123456"u8);
        byte[] alpha = WebpExample.BuildChunk("ALPH", "alpha"u8);
        byte[] lossy = WebpExample.BuildChunk("VP8 ", "lossy"u8);
        byte[] unknown = WebpExample.BuildChunk("SECR", "secret"u8);
        byte[] exif = WebpExample.BuildChunk("EXIF", TiffExample.BuildWithSecret(NoRotation));
        byte[] extended = WebpExample.BuildExtended(AllFlags);
        byte[] expected = WebpExample.BuildFile(
            WebpExample.BuildExtended(KeptFlags),
            profile,
            animation,
            WebpExample.BuildFrame(alpha, lossy),
            WebpExample.BuildFrame(_bitmap));
        byte[] dirty = WebpExample.BuildFile(
            extended,
            profile,
            unknown,
            animation,
            WebpExample.BuildFrame(alpha, lossy, unknown),
            WebpExample.BuildFrame(_bitmap),
            exif,
            WebpExample.BuildChunk("XMP ", "<xmp/>"u8));
        byte[] content = [.. dirty, .. "trailer"u8];

        byte[] clean = Clean(content);

        Assert.Equal(expected, clean);
    }

    [Fact(DisplayName = "Від EXIF лишається тільки поворот, і повторне чищення нічого не змінює")]
    public void BuildClean_WhenWebpIsRotated()
    {
        byte[] exif = WebpExample.BuildChunk("EXIF", TiffExample.BuildWithSecret(Rotation));
        byte[] minimalExif = WebpExample.BuildChunk("EXIF", TiffExample.BuildMinimal(Rotation));
        byte[] extended = WebpExample.BuildExtended(ExifFlag | XmpFlag);
        byte[] cleanExtended = WebpExample.BuildExtended(ExifFlag);
        byte[] content = WebpExample.BuildFile(extended, _bitmap, exif);
        byte[] expected = WebpExample.BuildFile(cleanExtended, _bitmap, minimalExif);

        byte[] clean = Clean(content);
        byte[] repeated = Clean(clean);

        Assert.Equal(expected, clean);
        Assert.Equal(expected, repeated);
    }

    [Fact(DisplayName = "Пропущений байт вирівнювання за останнім блоком — не пошкодження: чищення його дописує")]
    public void BuildClean_WhenPaddingIsMissing()
    {
        byte[] expected = WebpExample.BuildFile(_bitmap);
        byte[] content = WebpExample.BuildFile(_bitmap[..^1]);

        byte[] clean = Clean(content);

        Assert.Equal(expected, clean);
    }

    [Fact(DisplayName = "WebP, обірваний будь-де, — відмова")]
    public void ReadFile_WhenWebpIsCut()
    {
        byte[] content = WebpExample.BuildFile(WebpExample.BuildExtended(0), _bitmap);

        for (int length = 0; length < content.Length; length++)
        {
            byte[] cut = content[..length];
            AssertDamaged(cut);
        }
    }

    [Theory(DisplayName = "Розмір RIFF, більший за файл або замалий, — відмова")]
    [InlineData(uint.MaxValue)]
    [InlineData(int.MaxValue)]
    [InlineData(1000)]
    [InlineData(5)]
    [InlineData(0)]
    public void ReadFile_WhenSizeIsWrong(uint size)
    {
        byte[] content = WebpExample.BuildFile(_bitmap);
        BinaryPrimitives.WriteUInt32LittleEndian(content.AsSpan(SizeOffset), size);

        AssertDamaged(content);
    }

    [Theory(DisplayName = "Довжина блока за межами файла — відмова")]
    [InlineData(uint.MaxValue)]
    [InlineData(int.MaxValue)]
    [InlineData(5)]
    public void ReadFile_WhenChunkLengthIsWrong(uint length)
    {
        byte[] chunk = [.. _bitmap];
        BinaryPrimitives.WriteUInt32LittleEndian(chunk.AsSpan(SizeOffset), length);

        AssertDamaged(WebpExample.BuildFile(chunk));
    }

    [Fact(DisplayName = "Без зображення, з чужим першим блоком, хибним заголовком чи порожнім кадром — відмова")]
    public void BuildClean_WhenStructureIsWrong()
    {
        byte[] extended = WebpExample.BuildExtended(0);
        byte[] shortExtended = WebpExample.BuildChunk("VP8X", [0]);
        byte[] emptyFrame = WebpExample.BuildFrame();
        byte[] shortFrame = WebpExample.BuildChunk("ANMF", [0]);
        byte[] profile = WebpExample.BuildChunk("ICCP", "profile"u8);

        AssertDamaged(WebpExample.BuildFile());
        AssertDamaged(WebpExample.BuildFile(extended, profile));
        AssertDamaged(WebpExample.BuildFile(profile, _bitmap));
        AssertDamaged(WebpExample.BuildFile(shortExtended, _bitmap));
        AssertDamaged(WebpExample.BuildFile(extended, shortFrame));
        AssertDamaged(WebpExample.BuildFile(extended, emptyFrame));
    }

    private static byte[] Clean(byte[] content)
    {
        IReadOnlyList<WebpChunk> chunks = WebpChunkReader.ReadFile(content);
        ReadOnlyMemory<byte> clean = WebpCleaner.BuildClean(chunks);
        return clean.ToArray();
    }

    private static void AssertDamaged(byte[] content)
    {
        DomainException exception = Assert.Throws<DomainException>(() => Clean(content));
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Images_Damaged, exception.Message);
    }
}
