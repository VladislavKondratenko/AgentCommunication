using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Шляхи з .git/index версій 2–4; формат — gitformat-index у документації git.</summary>
internal sealed class GitIndex
{
    private const int VersionOffset = 4;
    private const int CountOffset = 8;
    private const int HeaderLength = 12;
    private const int MinimumVersion = 2;
    private const int CompressedVersion = 4;
    // 40 байтів відомостей про файл і 20 байтів SHA-1.
    private const int FlagsOffset = 60;
    private const int FlagsLength = 2;
    private const int ExtendedFlagsLength = 4;
    private const int ExtendedFlag = 0x4000;
    private const int Alignment = 8;
    private const byte PathTerminator = 0;
    private const int ExtensionHeaderLength = 8;
    private const int ExtensionSizeOffset = 4;
    private const int ChecksumLength = 20;
    private const int VarintBits = 7;
    private const int VarintMask = 0x7F;

    private readonly byte[] _content;

    private int _position;

    public GitIndex(byte[] content)
    {
        _content = content;
    }

    private static ReadOnlySpan<byte> Signature => "DIRC"u8;

    public GitIndexContent ReadContent()
    {
        int version = ReadNumber(VersionOffset);
        bool hasSignature = _content.AsSpan().StartsWith(Signature);
        if (hasSignature is false || version is < MinimumVersion or > CompressedVersion)
        {
            throw new InvalidDataException();
        }

        _position = HeaderLength;
        IReadOnlyList<byte[]> paths = ReadPaths(version);
        return new() { Paths = paths, IsPartial = ReadExtensions() };
    }

    private List<byte[]> ReadPaths(int version)
    {
        List<byte[]> paths = [];
        int count = ReadNumber(CountOffset);
        byte[] path = [];
        for (int index = 0; index < count; index++)
        {
            path = version == CompressedVersion ? ReadCompressedPath(path) : ReadPaddedPath();
            paths.Add(path);
        }

        return paths;
    }

    // Розширення з малої літери обов'язкове: без нього git вважає індекс незрозумілим, тож і перелік файлів неповний.
    private bool ReadExtensions()
    {
        bool hasRequired = false;
        int end = _content.Length - ChecksumLength;
        while (_position < end)
        {
            hasRequired |= char.IsAsciiLetterUpper((char)_content[_position]) is false;
            int size = ReadNumber(_position + ExtensionSizeOffset);
            if (size < 0 || size > end - _position - ExtensionHeaderLength)
            {
                throw new InvalidDataException();
            }

            _position += ExtensionHeaderLength + size;
        }

        // Не зійшлося з кінцем — формат не той, за який ми його прийняли, і прочитаним шляхам вірити не можна.
        return _position == end ? hasRequired : throw new InvalidDataException();
    }

    private int ReadNumber(int offset)
    {
        return BinaryPrimitives.ReadInt32BigEndian(_content.AsSpan(offset));
    }

    // Запис доповнено нулями до кратної восьми довжини, і бодай один нуль є завжди.
    private byte[] ReadPaddedPath()
    {
        int entryStart = _position;
        SkipFlags();
        byte[] path = ReadText();

        int lengthWithTerminator = _position - entryStart;
        int blockCount = (lengthWithTerminator + Alignment - 1) / Alignment;
        _position = entryStart + (blockCount * Alignment);
        return path;
    }

    // Версія 4 зберігає лише відмінність від попереднього шляху: скільки байтів відкинути з кінця і що дописати.
    private byte[] ReadCompressedPath(byte[] previous)
    {
        SkipFlags();
        int keptLength = previous.Length - ReadVarint();
        return [.. previous.AsSpan(0, keptLength), .. ReadText()];
    }

    private void SkipFlags()
    {
        int flagsStart = _position + FlagsOffset;
        int flags = BinaryPrimitives.ReadUInt16BigEndian(_content.AsSpan(flagsStart));
        bool isExtended = (flags & ExtendedFlag) != 0;
        _position = flagsStart + (isExtended ? ExtendedFlagsLength : FlagsLength);
    }

    private byte[] ReadText()
    {
        int length = _content.AsSpan(_position).IndexOf(PathTerminator);
        byte[] text = _content.AsSpan(_position, length).ToArray();
        _position += length + 1;
        return text;
    }

    private int ReadVarint()
    {
        byte current = _content[_position++];
        int value = current & VarintMask;
        while (current > VarintMask)
        {
            current = _content[_position++];
            value = ((value + 1) << VarintBits) + (current & VarintMask);
        }

        return value;
    }
}
