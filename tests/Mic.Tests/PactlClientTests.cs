using Mic.Audio;
using Mic.Shell;

namespace Mic.Tests;

public class PactlClientTests
{
    private const string CardsJson = """
        [
          {
            "name": "bluez_card.AA_BB_CC_DD_EE_FF",
            "properties": { "device.description": "Test Buds" },
            "profiles": {
              "off": { "description": "Off", "sinks": 0, "sources": 0, "priority": 0, "available": true },
              "headset-head-unit": { "description": "HFP", "sinks": 1, "sources": 1, "priority": 1, "available": true },
              "a2dp-sink": { "description": "A2DP", "sinks": 1, "sources": 0, "priority": 18, "available": true },
              "a2dp-sink-sbc_xq": { "description": "A2DP XQ", "sinks": 1, "sources": 0, "priority": 17, "available": true },
              "headset-head-unit-cvsd": { "description": "CVSD", "sinks": 1, "sources": 1, "priority": 2, "available": true }
            },
            "active_profile": "a2dp-sink"
          }
        ]
        """;

    private static Card TestCard => PactlClient.ParseCards(CardsJson).Single();

    [Fact]
    public void ParsesCard()
    {
        Assert.Equal("bluez_card.AA_BB_CC_DD_EE_FF", TestCard.Name);
        Assert.Equal("Test Buds", TestCard.Description);
        Assert.Equal("a2dp-sink", TestCard.ActiveProfile);
        Assert.Equal(5, TestCard.Profiles.Count);
    }

    [Fact]
    public void ParsesDefaultsAndNames()
    {
        var defaults = PactlClient.ParseDefaults(
            """{"default_sink_name":"speakers","default_source_name":"speakers.monitor"}""");

        Assert.Equal(new Defaults("speakers", "speakers.monitor"), defaults);
        Assert.Equal(["a", "b"], PactlClient.ParseNames("""[{"name":"a"},{"name":"b"}]"""));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[{}]")]
    public void ReportsUnexpectedOutput(string json) =>
        Assert.Throws<MicException>(() => PactlClient.ParseCards(json));

    [Fact]
    public void PrefersBetterCodecOverHigherPriorityCvsd() =>
        Assert.Equal("headset-head-unit", Headset.PickMicProfile(TestCard)?.Name);

    [Fact]
    public void FallsBackToCvsd()
    {
        var card = TestCard with { Profiles = TestCard.Profiles.Where(p => p.Name != "headset-head-unit").ToList() };

        Assert.Equal("headset-head-unit-cvsd", Headset.PickMicProfile(card)?.Name);
    }

    [Fact]
    public void PicksHighestPriorityPlaybackProfile() =>
        Assert.Equal("a2dp-sink", Headset.PickPlaybackProfile(TestCard)?.Name);

    [Theory]
    [InlineData("bluez_input.AA_BB_CC_DD_EE_FF.0", true)]
    [InlineData("bluez_input.AA:BB:CC:DD:EE:FF", true)]
    [InlineData("bluez_input.11_22_33_44_55_66.0", false)]
    [InlineData("bluez_output.AA_BB_CC_DD_EE_FF.1.monitor", false)]
    public void MatchesMicrophoneOfCard(string node, bool expected) =>
        Assert.Equal(expected, Headset.IsNodeOf(TestCard, node, "bluez_input."));
}
