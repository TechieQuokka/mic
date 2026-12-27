using Mic.Shell;

namespace Mic.Audio;

/// <summary>
/// The connected Bluetooth headset, as it was when it was looked up.
/// Bluetooth offers either high quality playback (A2DP) or a microphone with call quality sound (HFP).
/// </summary>
internal sealed class Headset
{
    private const string CardPrefix = "bluez_card.";
    private static readonly TimeSpan SwitchTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private readonly PactlClient _pactl;
    private readonly Card _card;

    private Headset(PactlClient pactl, Card card)
    {
        _pactl = pactl;
        _card = card;
    }

    public string Name => _card.Description;

    public string ActiveProfile => _card.ActiveProfile;

    public bool IsMicOn => _card.Profiles.Any(p => p.Name == ActiveProfile && p.Sources > 0);

    /// <summary>Finds the headset, preferring the one that is the default output.</summary>
    public static async Task<Headset?> FindAsync(PactlClient pactl, CancellationToken ct)
    {
        var cards = (await pactl.GetCardsAsync(ct)).Where(c => c.Name.StartsWith(CardPrefix)).ToList();
        if (cards.Count == 0)
        {
            return null;
        }

        var defaults = await pactl.GetDefaultsAsync(ct);
        var card = cards.FirstOrDefault(c => IsNodeOf(c, defaults.Sink, "bluez_output.")) ?? cards[0];
        return new Headset(pactl, card);
    }

    public static async Task<Headset> GetAsync(PactlClient pactl, CancellationToken ct) =>
        await FindAsync(pactl, ct)
        ?? throw new MicException("No Bluetooth headset is connected.");

    /// <summary>Switches to the microphone mode. Goes back to the previous mode if that fails.</summary>
    public async Task EnableMicAsync(CancellationToken ct)
    {
        if (IsMicOn)
        {
            return;
        }

        var profile = PickMicProfile(_card)
            ?? throw new MicException($"{Name} does not offer a microphone.");

        try
        {
            await SetProfileAsync(profile.Name, ct);
            await GetSourceAsync(ct);
        }
        catch
        {
            await RestoreAsync();
            throw;
        }
    }

    public async Task DisableMicAsync(CancellationToken ct)
    {
        if (!IsMicOn && ActiveProfile != "off")
        {
            return;
        }

        var profile = PickPlaybackProfile(_card)
            ?? throw new MicException($"{Name} does not offer a high quality mode.");

        await SetProfileAsync(profile.Name, ct);
    }

    /// <summary>Returns to the mode the headset was in when it was looked up, even after Ctrl+C.</summary>
    public async Task RestoreAsync()
    {
        using var timeout = new CancellationTokenSource(SwitchTimeout * 2);
        await SetProfileAsync(ActiveProfile, timeout.Token);
    }

    public Task<string> GetSourceAsync(CancellationToken ct) =>
        WaitForNodeAsync("bluez_input.", "microphone", _pactl.GetSourceNamesAsync, ct);

    public Task<string> GetSinkAsync(CancellationToken ct) =>
        WaitForNodeAsync("bluez_output.", "output", _pactl.GetSinkNamesAsync, ct);

    public bool IsMicSource(string source) => IsNodeOf(_card, source, "bluez_input.");

    /// <summary>CVSD is the 8 kHz fallback, so it is used only when nothing better is available.</summary>
    internal static CardProfile? PickMicProfile(Card card) => card.Profiles
        .Where(p => p is { Available: true, Sources: > 0, Sinks: > 0 })
        .OrderBy(p => p.Name.EndsWith("-cvsd"))
        .ThenByDescending(p => p.Priority)
        .FirstOrDefault();

    internal static CardProfile? PickPlaybackProfile(Card card) => card.Profiles
        .Where(p => p is { Available: true, Sources: 0, Sinks: > 0 })
        .OrderByDescending(p => p.Priority)
        .FirstOrDefault();

    /// <summary>Matches bluez_input.AA_BB.0 (or AA:BB) to bluez_card.AA_BB, ignoring monitors.</summary>
    internal static bool IsNodeOf(Card card, string node, string prefix)
    {
        var address = card.Name[CardPrefix.Length..];
        return node.Replace(':', '_').StartsWith(prefix + address) && !node.EndsWith(".monitor");
    }

    private async Task SetProfileAsync(string profile, CancellationToken ct)
    {
        var oldSink = (await _pactl.GetDefaultsAsync(ct)).Sink;
        await _pactl.SetCardProfileAsync(_card.Name, profile, ct);

        if (profile == "off")
        {
            return;
        }

        // The output is recreated by the switch. Keep it as the default if it was the default.
        var newSink = await GetSinkAsync(ct);
        if (IsNodeOf(_card, oldSink, "bluez_output.") && newSink != oldSink)
        {
            await _pactl.SetDefaultSinkAsync(newSink, ct);
        }
    }

    private async Task<string> WaitForNodeAsync(
        string prefix,
        string label,
        Func<CancellationToken, Task<IReadOnlyList<string>>> getNames,
        CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + SwitchTimeout;
        while (true)
        {
            var name = (await getNames(ct)).FirstOrDefault(n => IsNodeOf(_card, n, prefix));
            if (name is not null)
            {
                return name;
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new MicException($"The {label} of {Name} did not appear. Try reconnecting the headset.");
            }

            await Task.Delay(PollInterval, ct);
        }
    }
}
