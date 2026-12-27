namespace Mic.Shell;

internal static class Notifier
{
    /// <summary>Shows a desktop notification. Never fails: it is only a courtesy.</summary>
    public static async Task ShowAsync(string title, string body, string icon)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));

            // The hint makes a new notification replace the previous one instead of stacking.
            await ProcessRunner.RunAsync(
                "notify-send",
                ["--app-name=mic", $"--icon={icon}", "--hint=string:x-canonical-private-synchronous:mic", title, body],
                timeout.Token);
        }
        catch (Exception e) when (e is MicException or OperationCanceledException)
        {
        }
    }
}
