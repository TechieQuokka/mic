namespace Mic.Audio;

internal enum RecordingLevel
{
    Silent,
    Low,
    Good,
    Clipping,
}

internal sealed record RecordingReport(double PeakDb, RecordingLevel Level, int Dropouts);

internal static class RecordingAnalyzer
{
    private const double SilentBelowDb = -50;
    private const double LowBelowDb = -30;
    private const double ClippingFromDb = -0.1;

    private const double FrameSeconds = 0.005;
    private const int DeadPeak = 2;
    private const int ActivePeak = 300;
    private const int MinDropoutFrames = 2;
    private const int MaxDropoutFrames = 100;

    public static RecordingReport Analyze(ReadOnlySpan<short> samples, int sampleRate)
    {
        var peakDb = ToDb(Peak(samples));
        var level = peakDb switch
        {
            < SilentBelowDb => RecordingLevel.Silent,
            < LowBelowDb => RecordingLevel.Low,
            >= ClippingFromDb => RecordingLevel.Clipping,
            _ => RecordingLevel.Good,
        };

        return new RecordingReport(peakDb, level, CountDropouts(samples, sampleRate));
    }

    /// <summary>
    /// Counts short stretches of pure digital silence (10 to 500 ms) cut into the middle of audible sound.
    /// A natural pause fades out and keeps some background noise, a lost packet does neither.
    /// This is an estimate: noise suppression in the headset can look similar.
    /// </summary>
    private static int CountDropouts(ReadOnlySpan<short> samples, int sampleRate)
    {
        var frameSize = (int)(sampleRate * FrameSeconds);
        var peaks = new int[samples.Length / frameSize];
        for (var i = 0; i < peaks.Length; i++)
        {
            peaks[i] = Peak(samples.Slice(i * frameSize, frameSize));
        }

        var dropouts = 0;
        for (var i = 0; i < peaks.Length; i++)
        {
            if (peaks[i] > DeadPeak)
            {
                continue;
            }

            var start = i;
            while (i < peaks.Length && peaks[i] <= DeadPeak)
            {
                i++;
            }

            var length = i - start;
            if (length is >= MinDropoutFrames and <= MaxDropoutFrames
                && IsActiveNear(peaks, start - 1, -1)
                && IsActiveNear(peaks, i, 1))
            {
                dropouts++;
            }
        }

        return dropouts;
    }

    // The frame at the edge may be mostly silent, so its neighbour counts too.
    private static bool IsActiveNear(int[] peaks, int index, int step) =>
        IsActive(peaks, index) || IsActive(peaks, index + step);

    private static bool IsActive(int[] peaks, int index) =>
        index >= 0 && index < peaks.Length && peaks[index] >= ActivePeak;

    private static int Peak(ReadOnlySpan<short> samples)
    {
        var peak = 0;
        foreach (var sample in samples)
        {
            peak = Math.Max(peak, Math.Abs((int)sample));
        }

        return peak;
    }

    private static double ToDb(int peak) =>
        peak == 0 ? double.NegativeInfinity : 20 * Math.Log10(peak / 32768.0);
}
