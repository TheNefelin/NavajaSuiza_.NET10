using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Test;

public class PitchDetectionTests
{
    private const int SampleRate = 44100;
    private const int WindowSize = 8192;

    private static float[] Sine(double frequency, int count = WindowSize, double amplitude = 0.5, int sampleRate = SampleRate)
    {
        var samples = new float[count];
        for (var i = 0; i < count; i++)
            samples[i] = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * i / sampleRate));

        return samples;
    }

    private static double Cents(double detected, double expected) =>
        1200 * Math.Log2(detected / expected);

    [Theory]
    [InlineData(82.41)]
    [InlineData(110.00)]
    [InlineData(196.00)]
    [InlineData(329.63)]
    [InlineData(440.00)]
    public void Detect_PureSine_ReturnsFundamental(double frequency)
    {
        var detector = new YinPitchDetector();
        var result = detector.Detect(Sine(frequency), SampleRate);

        Assert.True(result.HasPitch);
        Assert.True(Math.Abs(Cents(result.FrequencyHz, frequency)) < 5,
            $"detectado {result.FrequencyHz:F2} Hz, esperado {frequency} Hz");
    }

    [Fact]
    public void Detect_LowBassE1_ReturnsFundamental()
    {
        var detector = new YinPitchDetector();
        var result = detector.Detect(Sine(41.20), SampleRate);

        Assert.True(result.HasPitch);
        Assert.True(Math.Abs(Cents(result.FrequencyHz, 41.20)) < 10,
            $"detectado {result.FrequencyHz:F2} Hz");
    }

    [Fact]
    public void Detect_HarmonicRichSignal_DoesNotReturnOctaveError()
    {
        var samples = new float[WindowSize];
        for (var i = 0; i < WindowSize; i++)
        {
            var t = 2 * Math.PI * 110.0 * i / SampleRate;
            samples[i] = (float)(0.4 * Math.Sin(t) + 0.4 * Math.Sin(2 * t) + 0.2 * Math.Sin(3 * t));
        }

        var detector = new YinPitchDetector();
        var result = detector.Detect(samples, SampleRate);

        Assert.True(result.HasPitch);
        Assert.True(Math.Abs(Cents(result.FrequencyHz, 110.0)) < 5,
            $"detectado {result.FrequencyHz:F2} Hz (posible error de octava)");
    }

    [Fact]
    public void Detect_Silence_ReturnsNoPitch()
    {
        var detector = new YinPitchDetector();
        var result = detector.Detect(new float[WindowSize], SampleRate);

        Assert.False(result.HasPitch);
    }

    [Fact]
    public void Map_440Hz_ReturnsA4()
    {
        var note = NoteMapper.Map(440);

        Assert.Equal("A", note.Name);
        Assert.Equal(4, note.Octave);
        Assert.Equal("A4", note.Display);
        Assert.Equal(0, note.Cents, 3);
    }

    [Fact]
    public void Map_SharpNote_ReturnsPositiveCents()
    {
        var sharp = 440 * Math.Pow(2, 1.0 / 1200);
        var note = NoteMapper.Map(sharp);

        Assert.Equal("A4", note.Display);
        Assert.Equal(1, note.Cents, 1);
    }

    [Fact]
    public void Map_LowBass_ReturnsE1()
    {
        var note = NoteMapper.Map(41.20);

        Assert.Equal("E1", note.Display);
    }

    [Fact]
    public void Smoother_ReturnsMedianOfWindow()
    {
        var smoother = new PitchSmoother(5);
        foreach (var value in new[] { 10.0, 20.0, 30.0, 40.0, 50.0 })
            smoother.Add(value);

        // Tras 10..50 la ventana es [10,20,30,40,50]; al añadir 60 sobrescribe 10:
        // [60,20,30,40,50] -> ordenado [20,30,40,50,60] -> mediana 40
        Assert.Equal(40.0, smoother.Add(60.0));
    }

    [Fact]
    public void Smoother_IgnoresOutlier()
    {
        var smoother = new PitchSmoother(5);
        foreach (var value in new[] { 100.0, 101.0, 100.5, 99.5, 100.2 })
            smoother.Add(value);

        // Un valor atípico no mueve la mediana.
        Assert.InRange(smoother.Add(500.0), 99.5, 101.0);
    }

    [Fact]
    public void Fft_RoundTrip_RestoresSignal()
    {
        var size = 64;
        var real = new float[size];
        var expected = new float[size];
        var imag = new float[size];
        var random = new Random(1234);

        for (var i = 0; i < size; i++)
        {
            expected[i] = (float)(random.NextDouble() * 2 - 1);
            real[i] = expected[i];
        }

        var fft = new Fft(size);
        fft.Forward(real, imag);
        fft.Inverse(real, imag);

        for (var i = 0; i < size; i++)
            Assert.Equal(expected[i], real[i], 4);
    }

    [Fact]
    public void Detect_DecayingGuitarLikeSignal_StaysOnFundamental()
    {
        var detector = new YinPitchDetector();
        var random = new Random(42);
        const double f0 = 110.0;
        var amplitudes = new[] { 0.25, 1.0, 0.5, 0.35, 0.2, 0.12 };   // fundamental débil

        for (var frame = 0; frame < 10; frame++)
        {
            var decay = Math.Pow(0.85, frame);
            var samples = new float[WindowSize];

            for (var i = 0; i < WindowSize; i++)
            {
                var t = 2 * Math.PI * f0 * i / SampleRate;
                double value = 0;
                for (var h = 0; h < amplitudes.Length; h++)
                    value += amplitudes[h] * decay * Math.Sin((h + 1) * t + h);

                samples[i] = (float)(value / amplitudes.Length + (random.NextDouble() - 0.5) * 0.01);
            }

            var result = detector.Detect(samples, SampleRate);
            Assert.True(result.HasPitch, $"frame {frame}: sin tono");
            Assert.True(Math.Abs(Cents(result.FrequencyHz, f0)) < 5,
                $"frame {frame}: detectado {result.FrequencyHz:F2} Hz ({Cents(result.FrequencyHz, f0):F1} cents)");
        }
    }

}
