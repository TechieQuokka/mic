using Mic.Audio;

namespace Mic.Tests;

public class RecordingAnalyzerTests
{
    private const int Rate = 48000;

    [Fact]
    public void DetectsDigitalSilence()
    {
        var report = RecordingAnalyzer.Analyze(new short[Rate], Rate);

        Assert.Equal(RecordingLevel.Silent, report.Level);
        Assert.Equal(double.NegativeInfinity, report.PeakDb);
        Assert.Equal(0, report.Dropouts);
    }

    [Theory]
    [InlineData(50, "Silent")]
    [InlineData(500, "Low")]
    [InlineData(10000, "Good")]
    [InlineData(32767, "Clipping")]
    public void ClassifiesLevel(int amplitude, string expected) =>
        Assert.Equal(expected, RecordingAnalyzer.Analyze(Tone(amplitude), Rate).Level.ToString());

    [Fact]
    public void ContinuousSoundHasNoDropouts() =>
        Assert.Equal(0, RecordingAnalyzer.Analyze(Tone(10000), Rate).Dropouts);

    [Fact]
    public void CountsGapsInsideSound()
    {
        var samples = Tone(10000);
        Silence(samples, startMs: 203, lengthMs: 30);
        Silence(samples, startMs: 600, lengthMs: 100);

        Assert.Equal(2, RecordingAnalyzer.Analyze(samples, Rate).Dropouts);
    }

    [Fact]
    public void IgnoresSilenceAtTheEdges()
    {
        var samples = Tone(10000);
        Silence(samples, startMs: 0, lengthMs: 100);
        Silence(samples, startMs: 900, lengthMs: 100);

        Assert.Equal(0, RecordingAnalyzer.Analyze(samples, Rate).Dropouts);
    }

    [Fact]
    public void IgnoresLongPauses()
    {
        var samples = Tone(10000);
        Silence(samples, startMs: 200, lengthMs: 600);

        Assert.Equal(0, RecordingAnalyzer.Analyze(samples, Rate).Dropouts);
    }

    /// <summary>One second of a 440 Hz tone.</summary>
    private static short[] Tone(int amplitude) => Enumerable.Range(0, Rate)
        .Select(i => (short)(amplitude * Math.Sin(2 * Math.PI * 440 * i / Rate)))
        .ToArray();

    private static void Silence(short[] samples, int startMs, int lengthMs) =>
        Array.Clear(samples, startMs * Rate / 1000, lengthMs * Rate / 1000);
}
