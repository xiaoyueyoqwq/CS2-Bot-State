using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;

namespace BotState;

public partial class BotState
{
    private readonly Dictionary<int, int> _reactionMs = new();
    private readonly Dictionary<int, float> _fireReadyAt = new();
    private readonly Dictionary<int, bool> _prevEnemyVisible = new();
    private readonly HashSet<int> _usedReactionMs = new();
    private readonly Dictionary<int, float> _reactionVisibleAt = new();
    private readonly Dictionary<int, int> _reactionEpisode = new();
    private readonly Dictionary<int, int> _reactionLoggedEpisode = new();
    private readonly Dictionary<int, float> _reactionUnmatchedFireLogAt = new();
    private readonly Dictionary<int, float> _enemyVisibleLostAt = new();
    private int _reactionEpisodeSequence;

    // Resets the Bot's look-around bookkeeping so it can reacquire threats
    private static void ResetLookAroundForBot(CCSPlayerController? player)
    {
        if (player == null || !player.IsValid || !player.IsBot) return;
        var pawn = player.PlayerPawn?.Value;
        if (pawn == null || !pawn.IsValid) return;
        var bot = pawn.Bot;
        if (bot == null) return;

        ref float inhibitLookAroundTimestamp = ref bot.InhibitLookAroundTimestamp;
        inhibitLookAroundTimestamp = 0f;

        ref int checkedHidingSpotCount = ref bot.CheckedHidingSpotCount;
        checkedHidingSpotCount = 0;

        ref float lookAroundStateTimestamp = ref bot.LookAroundStateTimestamp;
        lookAroundStateTimestamp = 0f;
    }
    //---------------------------------------------------------------------------------------
    // Removes the native early-round safe period for this Bot.
    private static void ApplyBotState(CCSPlayerController player)
    {
        var pawn = player.PlayerPawn.Value;
        if (pawn == null || !pawn.IsValid) return;

        var bot = pawn.Bot;
        if (bot == null) return;

        ref float safeTime = ref bot.SafeTime;
        safeTime = 0f;

        ref bool hasVisitedEnemySpawn = ref bot.HasVisitedEnemySpawn;
        hasVisitedEnemySpawn = true;
    }

    // Keeps native awareness and reaction timers at the existing per-tick values.
    private void UpdateBotBehavior(int idx, CCSBot bot, float now)
    {
        ref bool isSleeping = ref bot.IsSleeping;
        isSleeping = false;

        ref bool allowActive = ref bot.AllowActive;
        allowActive = true;

        ref bool isRapidFiring = ref bot.IsRapidFiring;
        ref float fireWeaponTimestamp = ref bot.FireWeaponTimestamp;
        ApplyReactionDelay(idx, bot, now, ref isRapidFiring, ref fireWeaponTimestamp);

        ref float peripheralTimestamp = ref bot.PeripheralTimestamp;
        peripheralTimestamp = 0.0f;

        // Alert
        CountdownTimer alertTimer = bot.AlertTimer;
        ref float alertduration = ref alertTimer.Duration;
        alertduration = 600.0f;

        ref float alerttimestamp = ref alertTimer.Timestamp;
        alerttimestamp = now + alertduration;

        ref float alerttimescale = ref alertTimer.Timescale;
        alerttimescale = 1.0f;
        // Never ignore enemies
        CountdownTimer ignoreEnemiesTimer = bot.IgnoreEnemiesTimer;

        ref float ignoreEnemiesduration = ref ignoreEnemiesTimer.Duration;
        ignoreEnemiesduration = 0.0f;

        ref float ignoreEnemiestimestamp = ref ignoreEnemiesTimer.Timestamp;
        ignoreEnemiestimestamp = 0.0f;

        ref float ignoreEnemiestimescale = ref ignoreEnemiesTimer.Timescale;
        ignoreEnemiestimescale = 1.0f;

        // Never lookat (panic)
        CountdownTimer panicTimer = bot.PanicTimer;

        ref float panicduration = ref panicTimer.Duration;
        panicduration = 0.0f;

        ref float panictimestamp = ref panicTimer.Timestamp;
        panictimestamp = 0.0f;

        ref float panictimescale = ref panicTimer.Timescale;
        panictimescale = 1.0f;
        // Never be surprised
        CountdownTimer surpriseTimer = bot.SurpriseTimer;

        ref float surpriseDuration = ref surpriseTimer.Duration;
        surpriseDuration = 0.0f;

        ref float surpriseTimestamp = ref surpriseTimer.Timestamp;
        surpriseTimestamp = 0.0f;

        ref float surpriseTimescale = ref surpriseTimer.Timescale;
        surpriseTimescale = 1.0f;
        // Always dodge
        ref bool isEnemySniperVisible = ref bot.IsEnemySniperVisible;
        isEnemySniperVisible = true;

        CountdownTimer sawEnemySniperTimer = bot.SawEnemySniperTimer;

        ref float sawEnemySniperduration = ref sawEnemySniperTimer.Duration;
        sawEnemySniperduration = 600.0f;

        ref float sawEnemySniperTimestamp = ref sawEnemySniperTimer.Timestamp;
        sawEnemySniperTimestamp = now + sawEnemySniperduration;

        ref float sawEnemySniperTimescale = ref sawEnemySniperTimer.Timescale;
        sawEnemySniperTimescale = 1.0f;
    }

    private bool TryGetReactionSettings(out int minMs, out int maxMs, out float jitterFrac)
    {
        minMs = 180;
        maxMs = 300;
        jitterFrac = 0.05f;
        if (!Config.EnableReactionDelay)
            return false;

        var settings = Config.ReactionDelay ?? new ReactionDelaySettings();
        minMs = settings.MinMilliseconds;
        maxMs = settings.MaxMilliseconds;
        jitterFrac = settings.JitterPercent / 100f;
        return true;
    }

    private void AssignReactionMsForAllBots()
    {
        if (!Config.EnableReactionDelay)
            return;

        foreach (var player in Utilities.FindAllEntitiesByDesignerName<CCSPlayerController>("cs_player_controller"))
        {
            if (!player.IsValid || !player.IsBot)
                continue;
            AssignReactionMs((int)player.Index);
        }
    }

    private int AssignReactionMs(int idx)
    {
        if (_reactionMs.TryGetValue(idx, out int existing))
            return existing;

        if (!TryGetReactionSettings(out int minMs, out int maxMs, out _))
            return 0;

        int span = Math.Max(1, maxMs - minMs + 1);
        int offset = _random.Next(span);
        int chosen = minMs + offset;
        bool unique = false;
        for (int i = 0; i < span; i++)
        {
            int candidate = minMs + (offset + i) % span;
            if (_usedReactionMs.Add(candidate))
            {
                chosen = candidate;
                unique = true;
                break;
            }
        }
        if (!unique)
            chosen = minMs + _random.Next(span);

        _reactionMs[idx] = chosen;
        if (Config.EnableReactionDelayDiagnostics)
        {
            Logger.LogInformation(
                "[ReactionDelayDiag] assign idx={Idx} reactionMs={ReactionMs} rangeMinMs={MinMs} rangeMaxMs={MaxMs}",
                idx, chosen, minMs, maxMs);
        }
        return chosen;
    }

    private void ApplyReactionDelay(
        int idx, CCSBot bot, float now, ref bool isRapidFiring, ref float fireWeaponTimestamp)
    {
        if (!TryGetReactionSettings(out _, out _, out float jitterFrac))
        {
            isRapidFiring = true;
            fireWeaponTimestamp = 0.0f;
            return;
        }

        int assignedMs = AssignReactionMs(idx);
        bool visible = bot.IsEnemyVisible;
        bool wasVisible = _prevEnemyVisible.GetValueOrDefault(idx, false);
        int suppressionMs = Config.ReactionDelay?.ReacquireSuppressionMilliseconds ?? 0;
        float suppressionSeconds = suppressionMs / 1000f;

        if (visible && !wasVisible)
        {
            float jitter = 1f + ((float)_random.NextDouble() * 2f - 1f) * jitterFrac;
            float nextReadyAt = now + assignedMs / 1000f * jitter;
            _fireReadyAt[idx] = nextReadyAt;
            double invisibleForMs = -1.0;
            bool prearmed = false;
            if (_enemyVisibleLostAt.Remove(idx, out float visibleLostAt))
            {
                invisibleForMs = Math.Round((now - visibleLostAt) * 1000f, 1);
                prearmed = suppressionMs > 0 && invisibleForMs <= suppressionMs;
            }
            if (Config.EnableReactionDelayDiagnostics)
            {
                int episode = ++_reactionEpisodeSequence;
                _reactionEpisode[idx] = episode;
                _reactionVisibleAt[idx] = now;
                Logger.LogInformation(
                    "[ReactionDelayDiag] acquire idx={Idx} episode={Episode} assignedMs={AssignedMs} delayMs={DelayMs} visibleAt={VisibleAt} readyAt={ReadyAt} invisibleForMs={InvisibleForMs} prearmed={Prearmed}",
                    idx, episode, assignedMs, Math.Round((nextReadyAt - now) * 1000f, 1),
                    Math.Round(now, 3), Math.Round(nextReadyAt, 3), invisibleForMs, prearmed);
            }
        }
        else if (!visible)
        {
            _fireReadyAt.Remove(idx);
            _reactionEpisode.Remove(idx);
            _reactionVisibleAt.Remove(idx);
            if (wasVisible)
            {
                _enemyVisibleLostAt[idx] = now;
                if (Config.EnableReactionDelayDiagnostics && suppressionMs > 0)
                {
                    Logger.LogInformation(
                        "[ReactionDelayDiag] lose idx={Idx} visibleLostAt={VisibleLostAt} suppressionUntil={SuppressionUntil}",
                        idx, Math.Round(now, 3), Math.Round(now + suppressionSeconds, 3));
                }
            }
        }

        _prevEnemyVisible[idx] = visible;

        bool delaying = false;
        float readyAt = 0.0f;
        if (visible && _fireReadyAt.TryGetValue(idx, out readyAt) && now < readyAt)
            delaying = true;

        bool reacquireSuppressing = false;
        if (!visible && suppressionMs > 0
            && _enemyVisibleLostAt.TryGetValue(idx, out float suppressionStartedAt))
        {
            reacquireSuppressing = now - suppressionStartedAt <= suppressionSeconds;
        }

        if (delaying)
        {
            isRapidFiring = false;
            fireWeaponTimestamp = readyAt;
        }
        else if (reacquireSuppressing)
        {
            isRapidFiring = false;
            fireWeaponTimestamp = now + assignedMs / 1000f;
        }
        else
        {
            isRapidFiring = true;
            fireWeaponTimestamp = 0.0f;
        }
    }

    private void RecordReactionDelayFire(CCSPlayerController shooter, CCSPlayerPawn pawn, CCSBot bot, int idx)
    {
        if (!Config.EnableReactionDelayDiagnostics)
            return;

        float now = Server.CurrentTime;
        string weapon = pawn.WeaponServices?.ActiveWeapon?.Value?.DesignerName ?? "unknown";
        if (!_reactionEpisode.TryGetValue(idx, out int episode)
            || !_reactionVisibleAt.TryGetValue(idx, out float visibleAt))
        {
            if (!bot.IsEnemyVisible)
                return;
            float lastUnmatchedLogAt = _reactionUnmatchedFireLogAt.GetValueOrDefault(idx, float.MinValue);
            if (now - lastUnmatchedLogAt < 2.0f)
                return;
            _reactionUnmatchedFireLogAt[idx] = now;
            double sinceLossMs = -1.0;
            bool suppressionActive = false;
            if (_enemyVisibleLostAt.TryGetValue(idx, out float visibleLostAt))
            {
                sinceLossMs = Math.Round((now - visibleLostAt) * 1000f, 1);
                int suppressionMs = Config.ReactionDelay?.ReacquireSuppressionMilliseconds ?? 0;
                suppressionActive = suppressionMs > 0 && sinceLossMs <= suppressionMs;
            }
            Logger.LogInformation(
                "[ReactionDelayDiag] fire-unmatched idx={Idx} name={Name} weapon={Weapon} assignedMs={AssignedMs} rapid={Rapid} fireTs={FireTs} fireAt={FireAt} sinceLossMs={SinceLossMs} suppressionActive={SuppressionActive}",
                idx, shooter.PlayerName, weapon, _reactionMs.GetValueOrDefault(idx, 0),
                bot.IsRapidFiring, Math.Round(bot.FireWeaponTimestamp, 3), Math.Round(now, 3),
                sinceLossMs, suppressionActive);
            return;
        }

        if (_reactionLoggedEpisode.TryGetValue(idx, out int loggedEpisode) && loggedEpisode == episode)
            return;

        float readyAt = _fireReadyAt.GetValueOrDefault(idx, 0f);
        double visibleToFireMs = Math.Round((now - visibleAt) * 1000f, 1);
        double readyDeltaMs = readyAt > 0f ? Math.Round((now - readyAt) * 1000f, 1) : double.NaN;
        Logger.LogInformation(
            "[ReactionDelayDiag] fire idx={Idx} name={Name} episode={Episode} weapon={Weapon} assignedMs={AssignedMs} visibleToFireMs={VisibleToFireMs} readyDeltaMs={ReadyDeltaMs} visibleAt={VisibleAt} readyAt={ReadyAt} fireAt={FireAt} rapid={Rapid} fireTs={FireTs}",
            idx, shooter.PlayerName, episode, weapon, _reactionMs.GetValueOrDefault(idx, 0),
            visibleToFireMs, readyDeltaMs, Math.Round(visibleAt, 3), Math.Round(readyAt, 3),
            Math.Round(now, 3), bot.IsRapidFiring, Math.Round(bot.FireWeaponTimestamp, 3));
        _reactionLoggedEpisode[idx] = episode;
    }

    private void ResetReactionRoundState()
    {
        _reactionMs.Clear();
        _fireReadyAt.Clear();
        _prevEnemyVisible.Clear();
        _usedReactionMs.Clear();
        _reactionVisibleAt.Clear();
        _reactionEpisode.Clear();
        _reactionLoggedEpisode.Clear();
        _reactionUnmatchedFireLogAt.Clear();
        _enemyVisibleLostAt.Clear();
    }
}
