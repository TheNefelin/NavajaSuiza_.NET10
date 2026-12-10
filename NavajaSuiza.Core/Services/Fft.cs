namespace NavajaSuiza.Core.Services;

/// <summary>
/// FFT radix-2 iterativa, in-place, sobre buffers reutilizables.
/// No asigna memoria por transformada una vez construida.
/// </summary>
public sealed class Fft
{
    private readonly int _size;
    private readonly float[] _cos;
    private readonly float[] _sin;
    private readonly int[] _bitReverse;

    public Fft(int size)
    {
        if (size < 2 || (size & (size - 1)) != 0)
            throw new ArgumentException("El tamaño debe ser una potencia de 2.", nameof(size));

        _size = size;
        _cos = new float[size / 2];
        _sin = new float[size / 2];

        for (var i = 0; i < size / 2; i++)
        {
            var angle = -2 * Math.PI * i / size;
            _cos[i] = (float)Math.Cos(angle);
            _sin[i] = (float)Math.Sin(angle);
        }

        var bits = (int)Math.Log2(size);
        _bitReverse = new int[size];
        for (var i = 0; i < size; i++)
            _bitReverse[i] = ReverseBits(i, bits);
    }

    public int Size => _size;

    public void Forward(float[] real, float[] imag) => Transform(real, imag, invert: false);

    public void Inverse(float[] real, float[] imag) => Transform(real, imag, invert: true);

    private void Transform(float[] real, float[] imag, bool invert)
    {
        for (var i = 0; i < _size; i++)
        {
            var j = _bitReverse[i];
            if (j > i)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imag[i], imag[j]) = (imag[j], imag[i]);
            }
        }

        for (var len = 2; len <= _size; len <<= 1)
        {
            var half = len / 2;
            var step = _size / len;

            for (var i = 0; i < _size; i += len)
            {
                for (var k = 0; k < half; k++)
                {
                    var twiddle = k * step;
                    var wr = _cos[twiddle];
                    var wi = invert ? -_sin[twiddle] : _sin[twiddle];

                    var a = i + k;
                    var b = a + half;

                    var xr = real[b] * wr - imag[b] * wi;
                    var xi = real[b] * wi + imag[b] * wr;

                    real[b] = real[a] - xr;
                    imag[b] = imag[a] - xi;
                    real[a] += xr;
                    imag[a] += xi;
                }
            }
        }

        if (!invert)
            return;

        var scale = 1f / _size;
        for (var i = 0; i < _size; i++)
        {
            real[i] *= scale;
            imag[i] *= scale;
        }
    }

    private static int ReverseBits(int value, int bits)
    {
        var result = 0;
        for (var i = 0; i < bits; i++)
        {
            result = (result << 1) | (value & 1);
            value >>= 1;
        }

        return result;
    }
}
