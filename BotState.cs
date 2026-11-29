using CounterStrikeSharp.API.Core;
using Microsoft.Extensions.Logging;
using System;

namespace BotState;

public partial class BotState : BasePlugin, IPluginConfig<BotStateConfig>
{
    public override string ModuleName => "Smarter-Bot";
    public override string ModuleVersion => "1.10.6+fork.3";
    public override string ModuleAuthor => "ed0ard & XBribo & unicbm";
    public override string ModuleDescription => "Make bots smarter";

    private const float NativeIdleRepathSeconds = 5.0f;
    private const float MinIdleRepathSeconds = 0.25f;
    private const float MaxIdleRepathSeconds = 30.0f;
    private const int DefaultStuckAbandonAttempts = 2;
    private const float StuckAbandonCooldownSeconds = 4.0f;

    private readonly Random _random = new Random();
    private float _idleRepathSeconds = NativeIdleRepathSeconds;
    private int _stuckAbandonAfter = DefaultStuckAbandonAttempts;

    public BotStateConfig Config { get; set; } = new();

    public void OnConfigParsed(BotStateConfig config)
    {
        Config = config ?? new BotStateConfig();
        Config.IdleRepath ??= new IdleRepathSettings();
        Config.ReactionDelay ??= new ReactionDelaySettings();
        Config.StuckLoop ??= new StuckLoopSettings();
        _idleRepathSeconds = NativeIdleRepathSeconds;
        _stuckAbandonAfter = DefaultStuckAbandonAttempts;

        if (Config.EnableCustomIdleRepath)
        {
            float requested = Config.IdleRepath.Seconds;
            if (!float.IsFinite(requested) || requested <= 0f)
            {
                Logger.LogWarning(
                    "EnableCustomIdleRepath is enabled but IdleRepath.Seconds is invalid ({Seconds}); using native {NativeSeconds}s.",
                    requested, NativeIdleRepathSeconds);
            }
            else
            {
                _idleRepathSeconds = Math.Clamp(
                    requested, MinIdleRepathSeconds, MaxIdleRepathSeconds);

                if (_idleRepathSeconds != requested)
                {
                    Logger.LogWarning(
                        "IdleRepath.Seconds {Requested}s is outside the supported range; clamped to {Effective}s.",
                        requested, _idleRepathSeconds);
                }
            }
        }

        var reaction = Config.ReactionDelay;
        int minMs = Math.Clamp(reaction.MinMilliseconds, 0, 2000);
        int maxMs = Math.Clamp(reaction.MaxMilliseconds, 0, 2000);
        if (maxMs < minMs)
            (minMs, maxMs) = (maxMs, minMs);
        float jitter = Math.Clamp(reaction.JitterPercent, 0f, 20f);
        if (minMs != reaction.MinMilliseconds
            || maxMs != reaction.MaxMilliseconds
            || jitter != reaction.JitterPercent)
        {
            Logger.LogWarning(
                "ReactionDelay clamped to {Min}–{Max}ms jitter {Jitter}%.",
                minMs, maxMs, jitter);
        }
        reaction.MinMilliseconds = minMs;
        reaction.MaxMilliseconds = maxMs;
        reaction.JitterPercent = jitter;
        int reacquireSuppressionMs = Math.Clamp(reaction.ReacquireSuppressionMilliseconds, 0, 5000);
        if (reacquireSuppressionMs != reaction.ReacquireSuppressionMilliseconds)
        {
            Logger.LogWarning(
                "ReactionDelay.ReacquireSuppressionMilliseconds {Requested} is outside 0–5000; clamped to {Effective}.",
                reaction.ReacquireSuppressionMilliseconds, reacquireSuppressionMs);
        }
        reaction.ReacquireSuppressionMilliseconds = reacquireSuppressionMs;

        int abandon = Math.Clamp(Config.StuckLoop.AbandonAfterAttempts, 1, 8);
        if (abandon != Config.StuckLoop.AbandonAfterAttempts)
        {
            Logger.LogWarning(
                "StuckLoop.AbandonAfterAttempts {Requested} is outside 1–8; clamped to {Effective}.",
                Config.StuckLoop.AbandonAfterAttempts, abandon);
        }
        Config.StuckLoop.AbandonAfterAttempts = abandon;
        _stuckAbandonAfter = abandon;
    }
}
