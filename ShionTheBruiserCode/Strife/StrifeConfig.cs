using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Everything about the Act 4 (Strife) Architect fight that is meant to be tweaked: the round cycle, health bars,
/// angry phase, Growing Impatience and Rings.
/// </summary>
public static class StrifeConfig
{
    // ── Fight cycle (since 2026-12-08) ──────────────────────────────────────
    // 3 rounds, each with its own Ring bar (RingBars). His bar is how many Rings the players must steal from him; while
    // he doesn't intend to attack, Ancient's Power makes each hit steal only its number of digits.
    // Round: he summons a boss carrying 1 emerald, then alternates "boss +Strength" and "Emerald Power + an elite of the
    // boss's act". Boss beaten → its emerald goes back, he powers up (AngryStrength) and attacks harder every turn.
    // Bar emptied → shockwave: his staff emeralds go back, every player loses all Rings, his summons die (a boss still
    // alive gives him its round's Strength), he takes the next staff emeralds and summons the next boss.
    // The 3rd bar emptied: no more bar, FinalStrength, and every player can make their Finish This.

    /// <summary>The boss he summons each round: an unfought boss of Act 1 (the visited variant first), then Act 2, then Act 3.</summary>
    public enum BossSlot
    {
        /// <summary>The Act 1 variant the party went through (Overgrowth or Underdocks).</summary>
        VisitedAct1,
        /// <summary>The Act 1 variant the party didn't go through.</summary>
        OtherAct1,
        Act2,
        Act3,
    }

    public static readonly IReadOnlyList<BossSlot> BossCycle = [BossSlot.VisitedAct1, BossSlot.Act2, BossSlot.Act3];

    /// <summary>How many emeralds (and Emerald Challenges) each boss of <see cref="BossCycle"/> carries (random colors).</summary>
    public static readonly IReadOnlyList<int> EmeraldsPerBoss = [1, 1, 1];

    /// <summary>
    /// How many emeralds he keeps on his staff each round (their challenges are on). Round 0 is always
    /// <see cref="ArchitectEmerald"/>; the next ones are random among those still seized.
    /// 1 + 1 + 2 on his staff and 1 per boss: all 7.
    /// </summary>
    public static readonly IReadOnlyList<int> StaffEmeraldsPerRound = [1, 1, 2];

    /// <summary>The emerald the Architect keeps on his staff in the first round.</summary>
    public const ChaosEmeraldColor ArchitectEmerald = ChaosEmeraldColor.Red;

    /// <summary>The emerald always handed to his first boss (the first challenge); the rest are shuffled.</summary>
    public const ChaosEmeraldColor FirstBossEmerald = ChaosEmeraldColor.Cyan;

    /// <summary>Strength he gives the boss on his "buff the boss" turns.</summary>
    public const int BossStrengthBuff = 3;

    /// <summary>
    /// Emerald Power: on his other summon-phase turns (with an elite summon), each Emerald Challenge of the boss's
    /// emerald gains <see cref="EmeraldPowerStacks"/>.
    /// </summary>
    public const int EmeraldPowerStacks = 1;

    /// <summary>
    /// He doesn't summon an elite while this many summoned groups (boss included) are still fighting.
    /// 2 = the boss and one elite: the layout has one spot behind (the boss) and one in front (the elite).
    /// </summary>
    public const int MaxGroupsAlive = 2; //todo : choose value

    // ── Ring bars (× players × (1 + PerExtraPlayer × extra players): ×1 solo, ×3 duo, ×6 for 3, ×10 for 4) ──

    /// <summary>His Ring bar, per round. Shown from the start of the fight.</summary>
    public static readonly IReadOnlyList<int> RingBars = [1000, 2000, 4000];

    public const decimal BarHpPerExtraPlayer = 0.5m;

    // ── Angry phase ──────────────────────────────────────────────────────────

    /// <summary>Strength he gains when that round's boss dies (he keeps it for the rest of the fight).</summary>
    public static readonly IReadOnlyList<int> AngryStrength = [50, 100, 150];

    /// <summary>Strength he gains once his 3rd bar is emptied (the Finish This phase).</summary>
    public const int FinalStrength = 150;

    /// <summary>His angry attack: this many hits of this damage (before Strength), one more hit each turn.</summary>
    public const int AngryHitDamage = 20;
    public const int AngryStartingHits = 3;
    public const int AngryExtraHitsPerTurn = 1;

    /// <summary>The Act 1 variants (the visited one is the run's first act).</summary>
    public static IReadOnlyList<ActModel> Act1Variants => [ModelDb.Act<Overgrowth>(), ModelDb.Act<Underdocks>()];

    /// <summary>Boss pools by act index (used when the visited act has no unfought boss left).</summary>
    public static IEnumerable<ActModel> ActsOfIndex(int actIndex) => actIndex switch
    {
        0 => Act1Variants,
        1 => [ModelDb.Act<Hive>()],
        _ => [ModelDb.Act<Glory>()],
    };

    /// <summary>
    /// Bosses the Architect never summons. Kaiser Crab's body is part of its own boss background (Crusher and Rocket look
    /// it up there), so it can't exist in the Architect's room: it hangs and crashes.
    /// </summary>
    public static readonly IReadOnlySet<Type> UnsummonableBosses = new HashSet<Type> { typeof(KaiserCrabBoss) };

    public static bool CanBeSummoned(EncounterModel encounter) => !UnsummonableBosses.Contains(encounter.GetType());

    // ── Rings ────────────────────────────────────────────────────────────────

    /// <summary>Every player starts the Architect fight with this many Rings.</summary>
    public const int StartingRings = 10;

    // ── Perfected Design (summoned bosses only, since 2026-11-29) ────────────

    /// <summary>His summoned bosses deal this much more damage (×) and have this much more Max HP (×). Elites don't get it.</summary>
    public const decimal PerfectedDesignDamageDealt = 2m;
    public const decimal PerfectedDesignHpMultiplier = 2m;

    // His summons have no Ring Bounty since 2026-11-26: whoever damages the Architect gains that many Rings instead
    // (ArchitectsDesign). The RingBounty power is kept, unused.

    // ── Multihit resistance (StrifeTodo2, since 2026-12-12) ──────────────────

    /// <summary>Each hit of an attack on him deals this much less than the previous one (of the full damage): 100%, 90%, 80%...</summary>
    public const decimal MultihitResistancePerHit = 0.1m;

    /// <summary>One attack hits him this many times at most: its further hits skip him.</summary>
    public const int MaxHitsPerAttack = 10;

    // ── Growing Impatience ───────────────────────────────────────────────────

    /// <summary>
    /// Growing Impatience (since 2026-12-01): every (Limit) cards a player plays in a turn, the Architect strikes that
    /// player with lightning for <see cref="ImpatienceDamage"/> (the 1st, 2nd, 3rd time in that turn). The 3rd time, that
    /// player's turn also ends. Since 2026-12-03 it's a real attack of his (Strength, Weak, Vulnerable… apply) and he says
    /// an "IMPATIENCE_LINE.N" each time. Limit = <see cref="StartingCardLimit"/> + Ascension level × <see cref="ImpatienceLimitPerAscension"/>.
    /// </summary>
    public const int StartingCardLimit = 10;
    public const int ImpatienceLimitPerAscension = 1;
    public static readonly IReadOnlyList<int> ImpatienceDamage = [40, 60, 80];

    /// <summary>Final phase (every emerald won back): the limit drops by this much each player turn, down to the minimum.</summary>
    public const int FinalImpatienceLimitDrop = 1;
    public const int MinImpatienceLimit = 1;

    public static int ImpatienceProcsToEndTurn => ImpatienceDamage.Count;

    // ── Architect lines ──────────────────────────────────────────────────────

    /// <summary>Number of "BOSS_BEATEN_LINE.N" loc entries (he says one when a boss he summoned is beaten or vanishes).</summary>
    public const int BossBeatenLineCount = 4;

    /// <summary>Number of "POWER_UP_LINE.N" loc entries (he says one when he powers up).</summary>
    public const int PowerUpLineCount = 4;

    /// <summary>Number of "EMERALD_LOST_LINE.N" loc entries (he says one with each shockwave, as his staff emeralds go back).</summary>
    public const int EmeraldLostLineCount = 4;

    /// <summary>Number of "IMPATIENCE_LINE.N" loc entries (he says one each time Growing Impatience strikes).</summary>
    public const int ImpatienceLineCount = 6;

    /// <summary>Number of "YOINK_LINE.N" loc entries (he says one when he takes the emeralds, at the first turn start).</summary>
    public const int YoinkLineCount = 5;

    /// <summary>Number of "FINALE_REACTION.N" loc entries (he says one while the Finish This cards spin).</summary>
    public const int FinaleReactionCount = 4;

    // ── Super Form ───────────────────────────────────────────────────────────

}
