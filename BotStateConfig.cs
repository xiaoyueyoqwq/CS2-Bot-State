using CounterStrikeSharp.API.Core;
using System.Text.Json.Serialization;

namespace BotState;

public sealed class IdleRepathSettings
{
    /// <summary>Seconds of low movement before the plugin requests a native repath.</summary>
    [JsonPropertyName("Seconds")]
    public float Seconds { get; set; } = 2.5f;
}

public sealed class ReactionDelaySettings
{
    /// <summary>Inclusive lower bound of the per-round assigned reaction, in milliseconds.</summary>
    [JsonPropertyName("MinMilliseconds")]
    public int MinMilliseconds { get; set; } = 180;

    /// <summary>Inclusive upper bound of the per-round assigned reaction, in milliseconds.</summary>
    [JsonPropertyName("MaxMilliseconds")]
    public int MaxMilliseconds { get; set; } = 300;

    /// <summary>
    /// Extra per-shot jitter as a percent of the assigned value.
    /// 5 with an assigned 200ms waits 190-210ms.
    /// </summary>
    [JsonPropertyName("JitterPercent")]
    public float JitterPercent { get; set; } = 5f;

    [JsonPropertyName("ReacquireSuppressionMilliseconds")]
    public int ReacquireSuppressionMilliseconds { get; set; } = 0;
}

public sealed class StuckLoopSettings
{
    /// <summary>
    /// After this many failed unstuck bumps in one stuck episode,
    /// expire LookAt and skip the current hiding-spot check.
    /// </summary>
    [JsonPropertyName("AbandonAfterAttempts")]
    public int AbandonAfterAttempts { get; set; } = 2;
}

public sealed class BotStateConfig : BasePluginConfig
{
    [JsonPropertyName("ConfigVersion")]
    public override int Version { get; set; } = 3;

    /// <summary>
    /// When false, preserve the native five-second idle-repath threshold.
    /// When true, use IdleRepath.Seconds.
    /// </summary>
    [JsonPropertyName("EnableCustomIdleRepath")]
    public bool EnableCustomIdleRepath { get; set; } = false;

    [JsonPropertyName("IdleRepath")]
    public IdleRepathSettings IdleRepath { get; set; } = new();

    /// <summary>
    /// When true, each bot gets a unique per-round reaction delay applied
    /// to the first shot after gaining visibility.
    /// </summary>
    [JsonPropertyName("EnableReactionDelay")]
    public bool EnableReactionDelay { get; set; } = true;

    [JsonPropertyName("ReactionDelay")]
    public ReactionDelaySettings ReactionDelay { get; set; } = new();

    [JsonPropertyName("EnableReactionDelayDiagnostics")]
    public bool EnableReactionDelayDiagnostics { get; set; } = false;

    /// <summary>
    /// When true, stop the per-tick stuck-jump wipe and abandon an
    /// unreachable look/hiding target after repeated failed unstuck bumps.
    /// </summary>
    [JsonPropertyName("EnableStuckLoopBreak")]
    public bool EnableStuckLoopBreak { get; set; } = true;

    [JsonPropertyName("StuckLoop")]
    public StuckLoopSettings StuckLoop { get; set; } = new();
}
