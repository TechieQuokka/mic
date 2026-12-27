using Mic.Audio;
using Mic.Shell;

namespace Mic.Commands;

internal enum SwitchTarget
{
    On,
    Off,
    Toggle,
}

internal static class SwitchCommand
{
    public static async Task RunAsync(PactlClient pactl, SwitchTarget target, CancellationToken ct)
    {
        // A toggle usually comes from a keyboard shortcut, where terminal output is not visible.
        var notify = target == SwitchTarget.Toggle;

        try
        {
            var headset = await Headset.GetAsync(pactl, ct);
            var turnOn = target == SwitchTarget.On || (target == SwitchTarget.Toggle && !headset.IsMicOn);

            if (turnOn)
            {
                await headset.EnableMicAsync(ct);
                await pactl.SetDefaultSourceAsync(await headset.GetSourceAsync(ct), ct);
                Output.Line($"{Output.Green("Mic ON")}   {headset.Name} {Output.Dim("(call quality sound)")}");
            }
            else
            {
                await headset.DisableMicAsync(ct);
                Output.Line($"{Output.Yellow("Mic OFF")}  {headset.Name} {Output.Dim("(high quality sound)")}");
            }

            if (notify)
            {
                await Notifier.ShowAsync(
                    turnOn ? "Mic ON" : "Mic OFF",
                    headset.Name,
                    turnOn ? "audio-input-microphone" : "audio-headphones");
            }
        }
        catch (MicException e) when (notify)
        {
            await Notifier.ShowAsync("Mic switch failed", e.Message, "dialog-error");
            throw;
        }
    }
}
