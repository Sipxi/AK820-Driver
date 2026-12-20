using System.Numerics;

namespace Ak820Driver.Audio.Analysis;

/// <summary>In-place iterative radix-2 FFT.</summary>
public static class FastFourierTransform
{
    /// <summary>Transforms the buffer in place.</summary>
    /// <param name="buffer">Samples; length must be a power of two.</param>
    /// <exception cref="ArgumentException">The length is not a power of two.</exception>
    public static void Forward(Span<Complex> buffer)
    {
        if (!BitOperations.IsPow2(buffer.Length))
        {
            throw new ArgumentException($"FFT length must be a power of two, got {buffer.Length}.", nameof(buffer));
        }

        ReorderByBitReversal(buffer);
        for (var blockSize = 2; blockSize <= buffer.Length; blockSize *= 2)
        {
            var angleStep = -2 * Math.PI / blockSize;
            for (var blockStart = 0; blockStart < buffer.Length; blockStart += blockSize)
            {
                CombineHalves(buffer.Slice(blockStart, blockSize), angleStep);
            }
        }
    }

    private static void CombineHalves(Span<Complex> block, double angleStep)
    {
        var half = block.Length / 2;
        for (var index = 0; index < half; index++)
        {
            var twiddle = Complex.FromPolarCoordinates(1, angleStep * index) * block[index + half];
            var even = block[index];
            block[index] = even + twiddle;
            block[index + half] = even - twiddle;
        }
    }

    private static void ReorderByBitReversal(Span<Complex> buffer)
    {
        var reversed = 0;
        for (var index = 1; index < buffer.Length; index++)
        {
            var bit = buffer.Length >> 1;
            for (; (reversed & bit) != 0; bit >>= 1)
            {
                reversed ^= bit;
            }

            reversed ^= bit;
            if (index < reversed)
            {
                (buffer[index], buffer[reversed]) = (buffer[reversed], buffer[index]);
            }
        }
    }
}
