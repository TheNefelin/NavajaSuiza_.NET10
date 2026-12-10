namespace NavajaSuiza.Core.Services;

/// <summary>Suaviza las estimaciones de frecuencia con un filtro de mediana deslizante.</summary>
public sealed class PitchSmoother
{
    private readonly double[] _values;
    private int _count;
    private int _index;

    public PitchSmoother(int size = 5)
    {
        if (size < 1)
            throw new ArgumentOutOfRangeException(nameof(size));

        _values = new double[size];
    }

    public void Reset()
    {
        _count = 0;
        _index = 0;
    }

    public double Add(double value)
    {
        _values[_index] = value;
        _index = (_index + 1) % _values.Length;
        if (_count < _values.Length)
            _count++;

        Span<double> copy = stackalloc double[_count];
        _values.AsSpan(0, _count).CopyTo(copy);
        copy.Sort();

        return copy[_count / 2];
    }
}
