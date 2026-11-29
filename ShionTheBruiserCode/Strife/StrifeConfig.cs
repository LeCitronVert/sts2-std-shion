using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Everything about the Act 4 (Strife) Architect fight that is meant to be tweaked: the summon cycle,
/// the buff cycle, Growing Impatience and the Super Form numbers.
/// </summary>
public static class StrifeConfig
{
    // ── Summon cycle (since 2026-11-28) ─────────────────────────────────────

    /// <summary>
    /// The 7 unfought bosses he summons, one per phase, in this order: 2 of the visited Act 1, 2 of the other Act 1,
    /// 2 of Act 2, 1 of Act 3. Each one carries a random Chaos Emerald (all 7 colors, shuffled at the start of the fight).
    /// </summary>
    public enum BossSlot
    {
        /// <summary>The Act 1 variant the party went through (Overgrowth or Underdocks).</summary>
        VisitedAct1,
        /// <summary>The Act 1 variant the party didn't go through.</summary>
        OtherAct1,
        Act2,
        Act3,
    }

    public static readonly IReadOnlyList<BossSlot> BossCycle =
    [
        BossSlot.VisitedAct1, BossSlot.VisitedAct1,
        BossSlot.OtherAct1, BossSlot.OtherAct1,
        BossSlot.Act2, BossSlot.Act2,
        BossSlot.Act3,
    ];

    /// <summary>
    /// Between boss summons, he alternates a buff (<see cref="BuffCycle"/>) and summoning the next elite of this list
    /// (it loops). He gains <see cref="SelfBlockPerMove"/> Block with each of these moves.
    /// </summary>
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
    /// He buffs instead of summoning an elite while this many summoned groups (boss included) are still fighting.
    /// 2 = the boss and one elite: the layout has one spot behind (the boss) and one in front (the elite).
    /// </summary>
    public const int MaxGroupsAlive = 2; //todo : choose value

    /// <summary>Block he gains with each buff / elite summon (× players).</summary>
    public const int SelfBlockPerMove = 30; //todo : choose value

    /// <summary>His health bar during a summon phase is the DPS-check bar × this.</summary>
    public const int SummonPhaseHpMultiplier = 10;

    /// <summary>Damage he takes (and Rings it gives) while anything he summoned is still fighting.</summary>
    public const decimal DamageTakenWhileSummons = 0.25m;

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

    // Since 2026-11-29 (emerald rework): with at least 1 Ring, an attack hit that would cost HP costs none and you lose
    // ALL your Rings instead (Sonic-style, see Rings). The old "÷10 on hit" divisor is gone.

    /// <summary>Rings each held Chaos Emerald gives whenever you deal damage to an enemy in an Elite or Boss fight.</summary>
    public const int RingsPerEmeraldOnEliteDamage = 1;

    /// <summary>Rings each Emerald passive spends the first time it applies in a fight (it doesn't apply below its cost).</summary>
    public const int RingsPerPassiveUse = 1;

    /// <summary>How much an Emerald passive's Ring cost goes up each time it applies (resets every fight).</summary>
    public const int PassiveRingCostIncrease = 1;

    // ── Perfected Design (summoned bosses only, since 2026-11-29) ────────────

    /// <summary>His summoned bosses deal this much more damage (×) and have this much more Max HP (×). Elites don't get it.</summary>
    public const decimal PerfectedDesignDamageDealt = 2m;
    public const decimal PerfectedDesignHpMultiplier = 2m;

    // His summons have no Ring Bounty since 2026-11-26: whoever damages the Architect gains that many Rings instead
    // (ArchitectsDesign). The RingBounty power is kept, unused.

    // ── Buff cycle (while summons are alive) ─────────────────────────────────

    public enum BuffKind
    {
        Strength,
        Block,
        Vigor,
        HealPercent,
        /// <summary>Every following buff gets stronger (one more tier).</summary>
        Intensify,
        /// <summary>Growing Impatience: one less card per turn.</summary>
        Impatience,
    }

    /// <summary>Since 2026-11-27 (harder Architect): three Intensify per 10 buffs instead of one, the first on his second buff.</summary>
    public static readonly IReadOnlyList<BuffKind> BuffCycle =
    [
        BuffKind.Strength, BuffKind.Intensify, BuffKind.Block, BuffKind.Vigor, BuffKind.Intensify,
        BuffKind.Strength, BuffKind.HealPercent, BuffKind.Intensify, BuffKind.Vigor, BuffKind.Impatience,
    ];

    /// <summary>Tier his buffs start at (each tier doubles them, see <see cref="BuffValue"/>). 1 = his first buffs are already doubled.</summary>
    public const int StartingTier = 1;

    /// <summary>Value of a buff at tier 0 (before any Intensify). Each Intensify doubles it.</summary>
    public static int BuffBaseValue(BuffKind kind) => kind switch
    {
        BuffKind.Strength => 2,
        BuffKind.Block => 20,
        BuffKind.Vigor => 7,
        BuffKind.HealPercent => 5,
        _ => 0,
    };

    /// <summary>The Block buff doesn't double: each Intensify adds this much Plating to it instead.</summary>
    public const int PlatingPerTier = 10;

    /// <summary>The heal buff never heals more than this % of Max HP.</summary>
    public const int MaxHealPercent = 50;

    public static int BuffValue(BuffKind kind, int tier) => kind switch
    {
        BuffKind.Block => BuffBaseValue(kind),
        BuffKind.HealPercent => Math.Min(MaxHealPercent, BuffBaseValue(kind) << Math.Min(tier, 16)),
        _ => BuffBaseValue(kind) << Math.Min(tier, 16),
    };

    public static int PlatingValue(int tier) => PlatingPerTier * tier;

    // ── Make Your Point (DPS checks) ─────────────────────────────────────────
    // When his summon-phase bar is emptied, his summons vanish and he's stunned; his bar comes back (CheckHp below) and
    // he attacks every turn until it's emptied again. Then he summons the next boss.

    /// <summary>Damage of his attack (total, split between the hits). Ascension 9 (Deadly Enemies) uses the second one.</summary>
    public const int CheckAttackDamage = 150;
    public const int CheckAttackDamageAscension = 225;

    /// <summary>Each consecutive turn he attacks in the same check, the damage is multiplied by (1 + this).</summary>
    public const decimal ConsecutiveAttackBoost = 0.5m;

    /// <summary>Each attack he made makes the later checks deal (this) more damage (additive) and one more hit.</summary>
    public const decimal AttackCycleDamageBoost = 0.2m;
    public const int AttackCycleExtraHits = 1;

    /// <summary>
    /// Health bar of a check: HpBase × players (dead ones too) × (1 + PerExtraPlayer × (players − 1)) × (1 + PerAttack × attacks
    /// he made). Ascension 8 (Tough Enemies) uses the second base. With 0.5 per extra player: ×1 solo, ×3 for 2 players,
    /// ×6 for 3, ×10 for 4.
    /// </summary>
    public const int CheckHpBase = 450;
    public const int CheckHpBaseAscension = 600;
    public const decimal CheckHpPerExtraPlayer = 0.5m;
    public const decimal CheckHpPerAttack = 0.2m;

    // ── Growing Impatience ───────────────────────────────────────────────────

    /// <summary>
    /// Growing Impatience (since 2026-11-28): every (Limit) cards a player plays in a turn, every enemy gains
    /// <see cref="ImpatienceStrength"/> Strength and <see cref="ImpatienceVigor"/> Vigor. The <see cref="ImpatienceProcsToEndTurn"/>th
    /// time in a turn, that player's turn ends.
    /// </summary>
    public const int StartingCardLimit = 10;
    public const int MinimumCardLimit = 1;
    public const int ImpatienceStrength = 10;
    public const int ImpatienceVigor = 20;
    public const int ImpatienceProcsToEndTurn = 3;

    // ── Architect lines ──────────────────────────────────────────────────────

    /// <summary>Number of "BIG_ATTACK_LINE.N" loc entries (he says one before preparing his big attack).</summary>
    public const int BigAttackLineCount = 8;

    /// <summary>Number of "YOINK_LINE.N" loc entries (he says one when he takes the emeralds, at the first turn start).</summary>
    public const int YoinkLineCount = 5;

    // ── Super Form ───────────────────────────────────────────────────────────

}
