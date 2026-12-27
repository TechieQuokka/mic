using System.ComponentModel;
using System.Diagnostics;

namespace Mic.Shell;

/// <summary>An expected failure whose message is shown to the user as is.</summary>
internal sealed class MicException(string message) : Exception(message);

internal static class ProcessRunner
{
    /// <summary>Runs a program to completion and returns its standard output.</summary>
    public static async Task<string> RunAsync(string fileName, IEnumerable<string> args, CancellationToken ct)
    {
        using var process = Start(fileName, args);
        process.StandardInput.Close();

        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);

        try
        {
            await process.WaitForExitAsync(ct);
            var output = await stdout;
            var error = await stderr;

            if (process.ExitCode != 0)
            {
                throw new MicException($"{fileName} failed: {error.Trim()}");
            }

            return output;
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            throw;
        }
    }

    /// <summary>Starts a program with all standard streams redirected.</summary>
    public static Process Start(string fileName, IEnumerable<string> args)
    {
        var info = new ProcessStartInfo(fileName, args)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // Keep numbers and messages in a stable format regardless of the user's locale.
        info.Environment["LC_ALL"] = "C";

        try
        {
            return Process.Start(info) ?? throw new MicException($"Could not start {fileName}.");
        }
        catch (Win32Exception)
        {
            throw new MicException($"{fileName} was not found. Is it installed?");
        }
    }

    public static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (InvalidOperationException)
        {
            // Already exited.
        }
    }
}
