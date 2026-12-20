using System.Numerics;
using Ak820Driver.Audio.Analysis;

namespace Ak820Driver.Audio.Tests.Analysis;

public sealed class FastFourierTransformTests
{
    [Fact]
    public void Impulse_has_a_flat_spectrum()
    {
        var buffer = new Complex[8];
        buffer[0] = Complex.One;

        FastFourierTransform.Forward(buffer);

        Assert.All(buffer, bin => Assert.Equal(1, bin.Magnitude, precision: 9));
    }

    [Fact]
    public void Cosine_lands_in_its_bin()
    {
        const int length = 64;
        const int bin = 5;
        var buffer = Enumerable.Range(0, length).Select(index => new Complex(Math.Cos(2 * Math.PI * bin * index / length), 0)).ToArray();

        FastFourierTransform.Forward(buffer);

        Assert.Equal(length / 2.0, buffer[bin].Magnitude, precision: 6);
        Assert.Equal(length / 2.0, buffer[length - bin].Magnitude, precision: 6);
        Assert.True(buffer[bin + 1].Magnitude < 1e-6);
    }

    [Fact]
    public void Length_that_is_not_a_power_of_two_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => FastFourierTransform.Forward(new Complex[6]));
    }
}
