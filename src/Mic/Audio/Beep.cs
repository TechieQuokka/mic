namespace Mic.Audio;

internal static class Beep
{
    private const double Frequency = 880;
    private const double Volume = 0.3;
    private const double ToneSeconds = 0.3;
    private const double FadeSeconds = 0.01;

    // A Bluetooth output needs a moment to wake up and would swallow the start of the tone.
    private const double LeadInSeconds = 0.25;

    public static short[] Create(int sampleRate)
    {
        var leadIn = (int)(LeadInSeconds * sampleRate);
        var tone = (int)(ToneSeconds * sampleRate);
        var fade = FadeSeconds * sampleRate;
        var samples = new short[leadIn + tone];

        for (var i = 0; i < tone; i++)
        {
            // Fade both ends to avoid clicks.
            var envelope = Math.Min(1, Math.Min(i, tone - i) / fade);
            var value = Math.Sin(2 * Math.PI * Frequency * i / sampleRate);
            samples[leadIn + i] = (short)(value * envelope * Volume * short.MaxValue);
        }

        return samples;
    }
}
