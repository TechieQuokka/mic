using System.Globalization;
using Mic.Audio;
using Mic.Shell;

namespace Mic.Commands;

internal static class TestCommand
{
    public const int DefaultSeconds = 5;
    public const int MaxSeconds = 60;

    public static bool TryParseSeconds(string value, out int seconds) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out seconds)
        && seconds is >= 1 and <= MaxSeconds;

    public static async Task RunAsync(PactlClient pactl, int seconds, CancellationToken ct)
    {
        var headset = await Headset.GetAsync(pactl, ct);
        var switched = !headset.IsMicOn;

        if (switched)
        {
            Output.Line(Output.Dim($"Turning on the {headset.Name} microphone..."));
            await headset.EnableMicAsync(ct);
        }

        try
        {
            var source = await headset.GetSourceAsync(ct);
            var sink = await headset.GetSinkAsync(ct);

            var recording = await AudioStream.RecordAsync(
                source,
                TimeSpan.FromSeconds(seconds),
                playCue: () => AudioStream.PlayAsync(sink, Beep.Create(AudioStream.SampleRate), ct),
                onRecording: () => Output.Line($"{Output.Red("● Recording")} {seconds}s, speak now"),
                ct);

            Output.Line($"{Output.Cyan("▶ Playing back")}");
            await AudioStream.PlayAsync(sink, recording, ct);

            PrintReport(RecordingAnalyzer.Analyze(recording, AudioStream.SampleRate));
        }
        finally
        {
            if (switched)
            {
                await headset.RestoreAsync();
                Output.Line(Output.Dim("Previous sound mode restored."));
            }
        }
    }

    private static void PrintReport(RecordingReport report)
    {
        var peak = double.IsNegativeInfinity(report.PeakDb)
            ? "no signal"
            : string.Create(CultureInfo.InvariantCulture, $"{report.PeakDb:0.0} dBFS");

        Output.Line();
        Output.Field("Level", report.Level switch
        {
            RecordingLevel.Silent => Output.Red($"silent ({peak})"),
            RecordingLevel.Low => Output.Yellow($"low ({peak})"),
            RecordingLevel.Clipping => Output.Yellow($"too loud, clipping ({peak})"),
            _ => Output.Green($"good ({peak})"),
        });
        Output.Field("Dropouts", report.Dropouts == 0
            ? Output.Green("none detected")
            : Output.Yellow($"{report.Dropouts} suspected"));
        Output.Field("Recording", "discarded (never written to disk)");
    }
}
