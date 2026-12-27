using System.Runtime.InteropServices;
using Mic.Shell;

namespace Mic.Audio;

/// <summary>Records and plays 16-bit mono audio through pacat. Audio stays in memory and never touches the disk.</summary>
internal static class AudioStream
{
    public const int SampleRate = 48000;

    private const int BytesPerSample = sizeof(short);
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(5);
    private static readonly string[] Format =
        ["--raw", "--format=s16le", $"--rate={SampleRate}", "--channels=1", "--client-name=mic"];

    /// <summary>
    /// Opens the microphone, plays the cue, then records for the given time.
    /// The microphone is opened first so that its start-up delay does not eat the first words.
    /// </summary>
    public static async Task<short[]> RecordAsync(
        string source,
        TimeSpan duration,
        Func<Task> playCue,
        Action onRecording,
        CancellationToken ct)
    {
        using var process = ProcessRunner.Start(
            "pacat", ["--record", $"--device={source}", "--latency-msec=50", .. Format]);
        process.StandardInput.Close();
        var stderr = process.StandardError.ReadToEndAsync(CancellationToken.None);
        var stream = process.StandardOutput.BaseStream;

        using var stall = new CancellationTokenSource(StallTimeout);
        // Killing the process ends any pending read, so nothing can hang here.
        using var onCancel = ct.Register(() => ProcessRunner.Kill(process));
        using var onStall = stall.Token.Register(() => ProcessRunner.Kill(process));

        async Task<int> ReadAsync(Memory<byte> target)
        {
            var count = await stream.ReadAsync(target, CancellationToken.None);
            if (count > 0)
            {
                stall.CancelAfter(StallTimeout);
                return count;
            }

            ct.ThrowIfCancellationRequested();
            throw new MicException(stall.IsCancellationRequested
                ? "The microphone stopped sending audio."
                : $"Recording failed: {(await stderr).Trim()}");
        }

        try
        {
            var scratch = new byte[4096];
            long discarded = await ReadAsync(scratch);

            var cue = playCue();
            while (!cue.IsCompleted)
            {
                discarded += await ReadAsync(scratch);
            }

            await cue;

            // Stay on a sample boundary, otherwise the recording would turn into noise.
            if (discarded % BytesPerSample != 0)
            {
                await ReadAsync(scratch.AsMemory(0, 1));
            }

            onRecording();

            var samples = new short[(int)(duration.TotalSeconds * SampleRate)];
            var recording = new byte[samples.Length * BytesPerSample];
            for (var filled = 0; filled < recording.Length;)
            {
                filled += await ReadAsync(recording.AsMemory(filled));
            }

            MemoryMarshal.Cast<byte, short>(recording).CopyTo(samples);
            return samples;
        }
        finally
        {
            ProcessRunner.Kill(process);
        }
    }

    /// <summary>Plays the samples and returns when they have been heard.</summary>
    public static async Task PlayAsync(string sink, short[] samples, CancellationToken ct)
    {
        using var process = ProcessRunner.Start("pacat", ["--playback", $"--device={sink}", .. Format]);
        using var onCancel = ct.Register(() => ProcessRunner.Kill(process));
        var stderr = process.StandardError.ReadToEndAsync(CancellationToken.None);

        try
        {
            await process.StandardInput.BaseStream.WriteAsync(MemoryMarshal.AsBytes(samples.AsSpan()).ToArray(), ct);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // pacat ended early. The exit code below tells why.
        }

        await process.WaitForExitAsync(ct);
        ct.ThrowIfCancellationRequested();

        if (process.ExitCode != 0)
        {
            throw new MicException($"Playback failed: {(await stderr).Trim()}");
        }
    }
}
