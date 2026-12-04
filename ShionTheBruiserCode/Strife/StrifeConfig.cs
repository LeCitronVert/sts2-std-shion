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
    // ── Fight cycle (since 2026-12-01) ──────────────────────────────────────
    // 3 rounds: he summons a boss carrying emeralds and defends (summon bar). Boss beaten or bar emptied → the boss
    // vanishes and drops its emeralds; he powers up (Strength) and attacks with more hits every turn (angry bar).
    // Angry bar emptied → stunned, he loses that Strength and blasts every player's Rings away; then the next boss.
    // The 3rd angry bar emptied: he's defeated.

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
    public static readonly IReadOnlyList<int> EmeraldsPerBoss = [1, 2, 3];

    /// <summary>The emerald the Architect keeps on his staff (its challenge is on him) until his first angry bar is emptied.</summary>
    public const ChaosEmeraldColor ArchitectEmerald = ChaosEmeraldColor.Red;

    /// <summary>The emerald always handed to his first boss (the first challenge); the rest are shuffled.</summary>
    public const ChaosEmeraldColor FirstBossEmerald = ChaosEmeraldColor.Blue;

    /// <summary>
    /// From this round on (0-based), every <see cref="EliteEveryTurns"/>th turn of a summon phase he summons the next elite
    /// of this list (it loops) instead of defending. Round 0 (Act 1 boss): he only defends.
    /// </summary>
    public const int ElitesFromRound = 1;
    public const int EliteEveryTurns = 2;

    /// <summary>
    /// Emerald Power (since 2026-12-04): every <see cref="EmeraldPowerEveryTurns"/>th turn of a summon phase (counted from
    /// the turn after the summon, on top of his defend or elite summon), each Emerald Challenge of the boss's emeralds
    /// gains <see cref="EmeraldPowerStacks"/>.
    /// </summary>
    public const int EmeraldPowerEveryTurns = 2;
    public const int EmeraldPowerStacks = 1;

    public static readonly IReadOnlyList<Func<EncounterModel>> EliteCycle =
    [
        ModelDb.Encounter<BygoneEffigyElite>, ModelDb.Encounter<ByrdonisElite>,
        ModelDb.Encounter<PhrogParasiteElite>, ModelDb.Encounter<SkulkingColonyElite>,
        ModelDb.Encounter<PhantasmalGardenersElite>, ModelDb.Encounter<TerrorEelElite>,
        ModelDb.Encounter<DecimillipedeElite>, ModelDb.Encounter<EntomancerElite>,
        ModelDb.Encounter<InfestedPrismsElite>, ModelDb.Encounter<KnightsElite>,
        ModelDb.Encounter<MechaKnightElite>, ModelDb.Encounter<SoulNexusElite>,
    ];

    /// <summary>
    /// He defends instead of summoning an elite while this many summoned groups (boss included) are still fighting.
    /// 2 = the boss and one elite: the layout has one spot behind (the boss) and one in front (the elite).
    /// </summary>
    public const int MaxGroupsAlive = 2; //todo : choose value

    /// <summary>Block he gains when he summons a boss and when he defends (× players).</summary>
    public const int SelfBlockPerMove = 30; //todo : choose value

    /// <summary>Damage he takes (and Rings it gives) while anything he summoned is still fighting.</summary>
    public const decimal DamageTakenWhileSummons = 0.25m;

    // ── Health bars (× players × (1 + PerExtraPlayer × extra players): ×1 solo, ×3 duo, ×6 for 3, ×10 for 4) ──

    /// <summary>His health bar while a boss he summoned is fighting (no bar on the turn he summons it).</summary>
    public const int SummonBarHp = 450;

    /// <summary>His health bar when he's angry, per round.</summary>
    public static readonly IReadOnlyList<int> AngryBarHp = [1000, 3000 /*todo : choose value*/, 4000];

    public const decimal BarHpPerExtraPlayer = 0.5m;

    // ── Angry phase ──────────────────────────────────────────────────────────

    /// <summary>Strength he gains when he powers up, per round. He loses it when his angry bar is emptied.</summary>
    public static readonly IReadOnlyList<int> AngryStrength = [50, 100, 200];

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
    public static int ImpatienceProcsToEndTurn => ImpatienceDamage.Count;

    // ── Architect lines ──────────────────────────────────────────────────────

    /// <summary>Number of "BOSS_BEATEN_LINE.N" loc entries (he says one when a boss he summoned is beaten or vanishes).</summary>
    public const int BossBeatenLineCount = 4;

    /// <summary>Number of "POWER_UP_LINE.N" loc entries (he says one when he powers up).</summary>
    public const int PowerUpLineCount = 4;

    /// <summary>Number of "EMERALD_LOST_LINE.N" loc entries (he says one when the players take the emerald on his staff).</summary>
    public const int EmeraldLostLineCount = 4;

    /// <summary>Number of "IMPATIENCE_LINE.N" loc entries (he says one each time Growing Impatience strikes).</summary>
    public const int ImpatienceLineCount = 6;

    /// <summary>Number of "YOINK_LINE.N" loc entries (he says one when he takes the emeralds, at the first turn start).</summary>
    public const int YoinkLineCount = 5;

    // ── Super Form ───────────────────────────────────────────────────────────

}
