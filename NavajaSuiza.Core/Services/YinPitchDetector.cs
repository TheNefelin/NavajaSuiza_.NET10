using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>
/// Detector de tono YIN (función de diferencia normalizada acumulada) con la
/// autocorrelación calculada por FFT. Preciso en frecuencias graves y sin
/// dependencias externas.
/// </summary>
public sealed class YinPitchDetector : IPitchDetector
{
    public const double DefaultThreshold = 0.15;

    private readonly double _minFrequency;
    private readonly double _maxFrequency;
    private readonly double _threshold;

    private int _windowSize;
    private int _fftSize;
    private Fft? _fft;
    private float[] _real = Array.Empty<float>();
    private float[] _imag = Array.Empty<float>();
    private double[] _cumulativeEnergy = Array.Empty<double>();
    private double[] _difference = Array.Empty<double>();
    private double[] _normalized = Array.Empty<double>();

    public YinPitchDetector(double minFrequency = 30, double maxFrequency = 1500, double threshold = DefaultThreshold)
    {
        if (minFrequency <= 0 || maxFrequency <= minFrequency)
            throw new ArgumentException("Rango de frecuencias inválido.");
        if (threshold <= 0 || threshold >= 1)
            throw new ArgumentException("El umbral debe estar entre 0 y 1.", nameof(threshold));

        _minFrequency = minFrequency;
        _maxFrequency = maxFrequency;
        _threshold = threshold;
    }

    public PitchResult Detect(ReadOnlySpan<float> samples, int sampleRate)
    {
        if (sampleRate <= 0 || samples.Length < 64)
            return default;

        EnsureBuffers(samples.Length);

        var n = samples.Length;

        Array.Clear(_real, 0, _fftSize);
        Array.Clear(_imag, 0, _fftSize);

        double energy = 0;
        for (var i = 0; i < n; i++)
        {
            var value = samples[i];
            _real[i] = value;
            energy += value * value;
        }

        if (energy <= 1e-12)
            return default;

        _cumulativeEnergy[0] = 0;
        for (var i = 0; i < n; i++)
            _cumulativeEnergy[i + 1] = _cumulativeEnergy[i] + samples[i] * samples[i];

        _fft!.Forward(_real, _imag);
        for (var i = 0; i < _fftSize; i++)
        {
            var re = _real[i];
            var im = _imag[i];
            _real[i] = re * re + im * im;
            _imag[i] = 0;
        }
        _fft.Inverse(_real, _imag);

        var minLag = Math.Max(2, (int)Math.Floor(sampleRate / _maxFrequency));
        var maxLag = Math.Min(n - 1, (int)Math.Ceiling(sampleRate / _minFrequency));
        if (maxLag <= minLag)
            return default;

        double runningSum = 0;
        _normalized[0] = 1;
        for (var tau = 1; tau <= maxLag; tau++)
        {
            var head = _cumulativeEnergy[n - tau];
            var tail = _cumulativeEnergy[n] - _cumulativeEnergy[tau];
            var difference = Math.Max(0, head + tail - 2 * _real[tau]);
            _difference[tau] = difference;

            runningSum += difference;
            _normalized[tau] = runningSum > 0 ? difference * tau / runningSum : 1;
        }

        var best = -1;
        for (var tau = minLag; tau <= maxLag; tau++)
        {
            if (_normalized[tau] >= _threshold)
                continue;

            while (tau + 1 <= maxLag && _normalized[tau + 1] < _normalized[tau])
                tau++;

            best = tau;
            break;
        }

        if (best == -1)
        {
            var min = double.MaxValue;
            for (var tau = minLag; tau <= maxLag; tau++)
            {
                if (_normalized[tau] < min)
                {
                    min = _normalized[tau];
                    best = tau;
                }
            }

            if (best == -1 || min > 0.5)
                return default;
        }

        var clarity = 1 - _normalized[best];
        var refined = ParabolicInterpolation(_normalized, best, maxLag);
        if (refined <= 0)
            return default;

        return new PitchResult(sampleRate / refined, clarity);
    }

    private void EnsureBuffers(int windowSize)
    {
        if (windowSize == _windowSize)
            return;

        _windowSize = windowSize;

        var fftSize = 1;
        while (fftSize < 2 * windowSize)
            fftSize <<= 1;

        _fftSize = fftSize;
        _fft = new Fft(fftSize);
        _real = new float[fftSize];
        _imag = new float[fftSize];
        _cumulativeEnergy = new double[windowSize + 1];
        _difference = new double[fftSize / 2];
        _normalized = new double[fftSize / 2];
    }

    private static double ParabolicInterpolation(double[] values, int index, int max)
    {
        if (index <= 1 || index >= max)
            return index;

        var left = values[index - 1];
        var center = values[index];
        var right = values[index + 1];

        var denominator = 2 * (2 * center - right - left);
        if (Math.Abs(denominator) < 1e-12)
            return index;

        var delta = (right - left) / denominator;
        return delta is < -1 or > 1 ? index : index + delta;
    }
}
