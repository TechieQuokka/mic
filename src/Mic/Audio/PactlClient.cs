using System.Text.Json;
using Mic.Shell;

namespace Mic.Audio;

internal sealed record CardProfile(string Name, int Sinks, int Sources, int Priority, bool Available);

internal sealed record Card(string Name, string Description, string ActiveProfile, IReadOnlyList<CardProfile> Profiles);

internal sealed record Defaults(string Sink, string Source);

/// <summary>Thin wrapper around the pactl command line tool.</summary>
internal sealed class PactlClient
{
    public async Task<IReadOnlyList<Card>> GetCardsAsync(CancellationToken ct) =>
        ParseCards(await RunAsync(["-f", "json", "list", "cards"], ct));

    public async Task<IReadOnlyList<string>> GetSourceNamesAsync(CancellationToken ct) =>
        ParseNames(await RunAsync(["-f", "json", "list", "short", "sources"], ct));

    public async Task<IReadOnlyList<string>> GetSinkNamesAsync(CancellationToken ct) =>
        ParseNames(await RunAsync(["-f", "json", "list", "short", "sinks"], ct));

    public async Task<Defaults> GetDefaultsAsync(CancellationToken ct) =>
        ParseDefaults(await RunAsync(["-f", "json", "info"], ct));

    public Task SetCardProfileAsync(string card, string profile, CancellationToken ct) =>
        RunAsync(["set-card-profile", card, profile], ct);

    public Task SetDefaultSourceAsync(string source, CancellationToken ct) =>
        RunAsync(["set-default-source", source], ct);

    public Task SetDefaultSinkAsync(string sink, CancellationToken ct) =>
        RunAsync(["set-default-sink", sink], ct);

    internal static IReadOnlyList<Card> ParseCards(string json) => Parse(json, root =>
        root.EnumerateArray().Select(card =>
        {
            var name = card.GetProperty("name").GetString()!;
            return new Card(
                name,
                GetDescription(card) ?? name,
                card.GetProperty("active_profile").GetString() ?? "off",
                card.GetProperty("profiles").EnumerateObject().Select(ParseProfile).ToList());
        }).ToList());

    internal static IReadOnlyList<string> ParseNames(string json) => Parse(json, root =>
        root.EnumerateArray().Select(node => node.GetProperty("name").GetString()!).ToList());

    internal static Defaults ParseDefaults(string json) => Parse(json, root => new Defaults(
        root.GetProperty("default_sink_name").GetString() ?? "",
        root.GetProperty("default_source_name").GetString() ?? ""));

    private static CardProfile ParseProfile(JsonProperty profile) => new(
        profile.Name,
        profile.Value.GetProperty("sinks").GetInt32(),
        profile.Value.GetProperty("sources").GetInt32(),
        profile.Value.GetProperty("priority").GetInt32(),
        profile.Value.GetProperty("available").GetBoolean());

    private static string? GetDescription(JsonElement card) =>
        card.TryGetProperty("properties", out var properties)
        && properties.TryGetProperty("device.description", out var description)
            ? description.GetString()
            : null;

    private static T Parse<T>(string json, Func<JsonElement, T> read)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return read(document.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new MicException($"Could not understand the output of pactl: {e.Message}");
        }
    }

    private static Task<string> RunAsync(string[] args, CancellationToken ct) =>
        ProcessRunner.RunAsync("pactl", args, ct);
}
