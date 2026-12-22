namespace Ak820Driver.Imaging.Tests;

/// <summary>
/// Writes small GIF files with a fixed four-color palette (black, red, blue, green). The pixel data
/// sends a clear code before every pixel, so the LZW table never grows and no compressor is needed.
/// </summary>
internal sealed class TestGifBuilder(int width, int height)
{
    public const byte Black = 0;
    public const byte Red = 1;
    public const byte Blue = 2;
    public const byte Green = 3;

    private const int MinimumCodeSize = 2;
    private const int CodeWidth = MinimumCodeSize + 1;
    private const int ClearCode = 1 << MinimumCodeSize;
    private const int EndCode = ClearCode + 1;
    private const byte DoNotDispose = 1 << 2;

    private static readonly byte[] Palette = [0, 0, 0, 255, 0, 0, 0, 0, 255, 0, 255, 0];

    private readonly List<byte> output = [];

    public TestGifBuilder AddFrame(byte colorIndex, int delayHundredths) =>
        AddFrame(0, 0, width, height, Enumerable.Repeat(colorIndex, width * height).ToArray(), delayHundredths);

    public TestGifBuilder AddFrame(int left, int top, int frameWidth, int frameHeight, byte[] colorIndices, int delayHundredths)
    {
        output.AddRange([0x21, 0xF9, 0x04, DoNotDispose]);
        WriteUInt16(delayHundredths);
        output.AddRange([0x00, 0x00]);
        output.Add(0x2C);
        WriteUInt16(left);
        WriteUInt16(top);
        WriteUInt16(frameWidth);
        WriteUInt16(frameHeight);
        output.Add(0x00);
        output.Add(MinimumCodeSize);
        WriteSubBlocks(EncodePixels(colorIndices));
        return this;
    }

    public byte[] Build()
    {
        var file = new List<byte>();
        file.AddRange("GIF89a"u8.ToArray());
        file.AddRange(BitConverter.GetBytes((ushort)width));
        file.AddRange(BitConverter.GetBytes((ushort)height));
        file.AddRange([0xF1, 0x00, 0x00]);
        file.AddRange(Palette);
        file.AddRange(output);
        file.Add(0x3B);
        return file.ToArray();
    }

    private static byte[] EncodePixels(byte[] colorIndices)
    {
        var codes = colorIndices.SelectMany(colorIndex => new[] { ClearCode, colorIndex }).Append(EndCode);
        var bytes = new List<byte>();
        int buffer = 0, bufferedBits = 0;
        foreach (var code in codes)
        {
            buffer |= code << bufferedBits;
            bufferedBits += CodeWidth;
            while (bufferedBits >= 8)
            {
                bytes.Add((byte)buffer);
                buffer >>= 8;
                bufferedBits -= 8;
            }
        }

        if (bufferedBits > 0)
        {
            bytes.Add((byte)buffer);
        }

        return bytes.ToArray();
    }

    private void WriteSubBlocks(byte[] data)
    {
        foreach (var block in data.Chunk(byte.MaxValue))
        {
            output.Add((byte)block.Length);
            output.AddRange(block);
        }

        output.Add(0x00);
    }

    private void WriteUInt16(int value)
    {
        output.Add((byte)value);
        output.Add((byte)(value >> 8));
    }
}
