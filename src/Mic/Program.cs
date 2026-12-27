using System.Runtime.InteropServices;
using Mic.Audio;
using Mic.Commands;
using Mic.Shell;

const int Success = 0;
const int Failure = 1;
const int UsageError = 2;
const int Cancelled = 130;

using var cts = new CancellationTokenSource();

// Cancel instead of dying, so a running test can restore the audio mode first.
void OnSignal(PosixSignalContext context)
{
    context.Cancel = true;
    cts.Cancel();
}

using var sigInt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
using var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
using var sigHup = PosixSignalRegistration.Create(PosixSignal.SIGHUP, OnSignal);

var pactl = new PactlClient();

try
{
    switch (args)
    {
        case [] or ["status"]:
            await StatusCommand.RunAsync(pactl, cts.Token);
            return Success;

        case ["on"]:
            await SwitchCommand.RunAsync(pactl, SwitchTarget.On, cts.Token);
            return Success;

        case ["off"]:
            await SwitchCommand.RunAsync(pactl, SwitchTarget.Off, cts.Token);
            return Success;

        case ["toggle"]:
            await SwitchCommand.RunAsync(pactl, SwitchTarget.Toggle, cts.Token);
            return Success;

        case ["test"]:
            await TestCommand.RunAsync(pactl, TestCommand.DefaultSeconds, cts.Token);
            return Success;

        case ["test", var value]:
            if (!TestCommand.TryParseSeconds(value, out var seconds))
            {
                Output.Error($"Seconds must be a whole number from 1 to {TestCommand.MaxSeconds}.");
                return UsageError;
            }

            await TestCommand.RunAsync(pactl, seconds, cts.Token);
            return Success;

        case ["help" or "-h" or "--help"]:
            Output.Usage();
            return Success;

        default:
            Output.Error($"Unknown command: {string.Join(' ', args)}");
            Output.Usage();
            return UsageError;
    }
}
// Ctrl+C also reaches child processes, so a cancelled run can surface as a MicException.
catch (Exception e) when (cts.IsCancellationRequested && e is (OperationCanceledException or MicException))
{
    Output.Warning("Cancelled.");
    return Cancelled;
}
catch (MicException e)
{
    Output.Error(e.Message);
    return Failure;
}
