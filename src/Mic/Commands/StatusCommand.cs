using Mic.Audio;
using Mic.Shell;

namespace Mic.Commands;

internal static class StatusCommand
{
    public static async Task RunAsync(PactlClient pactl, CancellationToken ct)
    {
        var headset = await Headset.FindAsync(pactl, ct);
        var source = (await pactl.GetDefaultsAsync(ct)).Source;

        if (headset is null)
        {
            Output.Field("Headset", Output.Red("not connected"));
        }
        else
        {
            Output.Field("Headset", $"{Output.Bold(headset.Name)} {Output.Green("connected")}");
            Output.Field("Mic", headset.IsMicOn ? Output.Green("ON") : Output.Yellow("OFF"));
            Output.Field("Sound", DescribeSound(headset));
        }

        Output.Field("Input", DescribeInput(headset, source));
    }

    private static string DescribeSound(Headset headset)
    {
        var profile = Output.Dim($"({headset.ActiveProfile})");
        return headset switch
        {
            { ActiveProfile: "off" } => $"{Output.Red("off")} {profile}",
            { IsMicOn: true } => $"{Output.Yellow("call quality")} {profile}",
            _ => $"{Output.Green("high quality")} {profile}",
        };
    }

    private static string DescribeInput(Headset? headset, string source)
    {
        if (headset?.IsMicSource(source) == true)
        {
            return Output.Green($"{headset.Name} microphone");
        }

        // Recording from a monitor captures what is being played, not the user's voice.
        return source.EndsWith(".monitor")
            ? Output.Yellow("no microphone, apps would record the sound being played")
            : source;
    }
}
