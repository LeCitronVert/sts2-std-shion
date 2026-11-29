using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using static ShionTheBruiser.ShionTheBruiserCode.Strife.StrifeConfig;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Act 4 Architect (reworked 2026-11-28): the game's Architect sprite with an AI of phases.
/// <list type="bullet">
/// <item>The fight starts with every player's emeralds circling around them. Once the first turn starts (their passives
/// applied), he takes all 7 (a random "Yoink" line, <see cref="StrifeConfig.YoinkLineCount"/>) and they circle above him
/// (<see cref="IsSeized"/>): the players keep their passives, but can't use their Bursts until they win them back. Won
/// back, an emerald circles above its players.</item>
/// <item>Summon phase: he summons the next boss of <see cref="StrifeConfig.BossCycle"/> and gives it an emerald (its
/// Emerald Challenge is on while it lives, see <see cref="EmeraldBearer"/>). His health bar shows up
/// (<see cref="StrifeConfig.SummonPhaseHpMultiplier"/> × a DPS check's). Then he alternates a buff and an elite summon,
/// gaining Block each time. He takes <see cref="StrifeConfig.DamageTakenWhileSummons"/> damage while his summons are
/// still fighting (<see cref="FieldExperiment"/>). Beating the boss gives its emerald back to every player.</item>
/// <item>Emptying that bar: his summons vanish (an emerald still carried is given back), he's stunned, and his bar comes
/// back as a DPS check (<see cref="MakeYourPoint"/>): he attacks hard every turn until it's emptied again.</item>
/// <item>Then the next boss (he clears his debuffs first). After the last boss's DPS check, he's "defeated".</item>
/// </list>
/// </summary>
public sealed class StrifeArchitect : CustomMonsterModel
{
    private const string LocPrefix = "SHIONTHEBRUISER-STRIFE_ARCHITECT";

    public const int InfiniteHp = 999999;

    public override int MinInitialHp => InfiniteHp;
    public override int MaxInitialHp => InfiniteHp;

    public override string? CustomVisualPath => SceneHelper.GetScenePath("creature_visuals/architect");

    public override bool ShouldDisappearFromDoom => false;

    // ── Fight state (deterministic, the same on every client) ───────────────

    public enum FightPhase
    {
        /// <summary>His next move summons the next boss (fight start, or after a DPS check).</summary>
        NeedBoss,
        /// <summary>A boss was summoned: buffs and elites until his health bar is emptied.</summary>
        Summons,
        /// <summary>DPS check: he attacks every turn until his health bar is emptied.</summary>
        Check,
        /// <summary>Every boss went through: he's "defeated" on his next move.</summary>
        Done,
    }

    public FightPhase Phase { get; private set; } = FightPhase.NeedBoss;

    /// <summary>Next boss of <see cref="StrifeConfig.BossCycle"/>.</summary>
    public int NextBossIndex { get; private set; }

    /// <summary>Next elite of <see cref="StrifeConfig.EliteCycle"/>.</summary>
    public int NextEliteIndex { get; private set; }

    /// <summary>During a summon phase: true when his next move is an elite summon (it alternates with buffs).</summary>
    private bool _eliteNext;

    public int BuffIndex { get; private set; }

    /// <summary>His buffs' tier: <see cref="StrifeConfig.StartingTier"/> + how many Intensify buffs he did.</summary>
    public int Tier { get; private set; } = StartingTier;

    /// <summary>Strength his own buffs gave him (shared with summons that join later; debuffs don't count).</summary>
    public int SharedStrength { get; private set; }

    /// <summary>Attack turns he made this fight (every check after that is stronger: more damage, more hits, more HP).</summary>
    public int AttackTurns { get; private set; }

    /// <summary>A DPS check is running: he attacks every turn until his bar is emptied.</summary>
    public bool InCheck => Phase == FightPhase.Check;

    /// <summary>His health bar is shown (summon phase or DPS check).</summary>
    public bool ShowsBar => Phase is FightPhase.Summons or FightPhase.Check;

    /// <summary>What's left of his current health bar.</summary>
    public int BarHp { get; private set; }

    /// <summary><see cref="AttackTurns"/> when the current check started (the check's scaling).</summary>
    private int _attacksBeforeCheck;

    /// <summary>Attacks made in the current check (each one boosts the next).</summary>
    private int _consecutiveAttacks;

    /// <summary>Damage taken this fight (his score).</summary>
    public long TotalDamage { get; private set; }

    private List<ModelId>? _summonedBosses;

    /// <summary>Emerald of each boss of the cycle (shuffled on his first summon).</summary>
    private List<ChaosEmeraldColor>? _bossColors;

    /// <summary>Emeralds the players don't have back yet. Created on first use (see GrowingImpatience).</summary>
    private HashSet<ChaosEmeraldColor>? _seized;

    /// <summary>He took the emeralds (start of the first player turn). Before that, they still circle the players.</summary>
    public bool HasTakenEmeralds { get; private set; }

    /// <summary>The boss carrying an emerald right now (all of its encounter's creatures) and that emerald.</summary>
    private List<Creature>? _bossGroup;
    private ChaosEmeraldColor? _bossColor;

    /// <summary>Summoned groups (one per encounter) that are still in the fight.</summary>
    private List<List<Creature>>? _groups;

    public event Action<StrifeArchitect>? DamageChanged;

    /// <summary>Visual only: the fight started, the players' emeralds circle around them.</summary>
    public static event Action<StrifeArchitect>? FightStarted;

    /// <summary>Visual only: he takes every emerald from the players (start of the first turn).</summary>
    public static event Action<StrifeArchitect>? EmeraldsTaken;

    /// <summary>Visual only: an emerald left his orbit (given to a boss) or came back to the players.</summary>
    public static event Action<StrifeArchitect>? EmeraldsChanged;

    /// <summary>Visual only: an emerald leaves his orbit and is absorbed by the boss it's given to (see <see cref="EmeraldOrbit"/>).</summary>
    public static event Action<StrifeArchitect, ChaosEmeraldColor, Creature>? EmeraldGiven;

    /// <summary>Visual only: a beaten boss's emerald comes back out of it and is absorbed by the players. The bearer may be gone.</summary>
    public static event Action<StrifeArchitect, ChaosEmeraldColor, Creature?>? EmeraldReturned;

    /// <summary>True while a boss encounter's creatures are being added (they get <see cref="PerfectedDesign"/>).</summary>
    public bool SummoningBoss { get; private set; }

    public IReadOnlySet<ChaosEmeraldColor> Seized => _seized ??= [.. ChaosEmeraldHelper.AllColors];

    /// <summary>Emeralds still circling around him (taken, seized, and not carried by a boss right now).</summary>
    public IEnumerable<ChaosEmeraldColor> OrbitingEmeralds => HasTakenEmeralds ? Seized.Where(c => c != _bossColor) : [];

    public void AddDamage(int amount)
    {
        if (amount <= 0) return;
        TotalDamage += amount;
        StrifeScores.CurrentRunDamage = TotalDamage;
        DamageChanged?.Invoke(this);
    }

    private ArchitectsDesign? Design => Creature.GetPower<ArchitectsDesign>();

    public bool AnySummonAlive => CombatState.GetTeammatesOf(Creature).Any(c => c != Creature && IsStillFighting(c));

    /// <summary>
    /// Alive, or "dead" but held in the fight by a power that brings it back (Test Subject's first two phases,
    /// Waterfall Giant about to blow): the same powers that stop the base game's combat from ending.
    /// </summary>
    public static bool IsStillFighting(Creature creature) =>
        creature.IsAlive || creature.Powers.Any(p => p.ShouldStopCombatFromEnding() && !p.ShouldCreatureBeRemovedFromCombatAfterDeath(creature));

    /// <summary>
    /// Whether that emerald is still taken from the players by the Architect of their current fight. Since 2026-11-29
    /// its passive still applies; only its Burst (Emerald wheel section / Emerald Power card) is off until it's won back.
    /// </summary>
    public static bool IsSeized(Player player, ChaosEmeraldColor color) =>
        Of(player) is { HasTakenEmeralds: true } architect && architect.Seized.Contains(color);

    /// <summary>The Act 4 Architect of the player's current fight, if any.</summary>
    public static StrifeArchitect? Of(Player player) =>
        player.Creature.CombatState?.Enemies.Select(e => e.Monster).OfType<StrifeArchitect>().FirstOrDefault();

    /// <summary>Whether the player's current fight is the Act 4 Architect's.</summary>
    public static bool InArchitectFight(Player player) => Of(player) != null;

    private int GroupsAlive => _groups?.Count(g => g.Any(IsStillFighting)) ?? 0;

    private static bool HasAscension(AscensionLevel level)
    {
        // The canonical model (Bestiary, previews outside of a run) has no run
        try { return AscensionHelper.HasAscension(level); }
        catch (InvalidOperationException) { return false; }
        catch (NullReferenceException) { return false; }
    }

    private int PlayerCount
    {
        get
        {
            try { return Math.Max(1, CombatState.Players.Count); }
            catch (InvalidOperationException) { return 1; }
            catch (NullReferenceException) { return 1; }
        }
    }

    /// <summary>Hits of the current check's attacks: one more for every attack he made before it.</summary>
    public int CheckHits => 1 + AttackCycleExtraHits * _attacksBeforeCheck;

    /// <summary>Total damage of his next attack (split between <see cref="CheckHits"/>), before Strength and Vigor.</summary>
    public int CheckTotalDamage
    {
        get
        {
            decimal damage = HasAscension(AscensionLevel.DeadlyEnemies) ? CheckAttackDamageAscension : CheckAttackDamage;
            damage *= 1m + AttackCycleDamageBoost * _attacksBeforeCheck;
            for (var i = 0; i < _consecutiveAttacks; i++) damage *= 1m + ConsecutiveAttackBoost;
            return (int)Math.Ceiling(damage);
        }
    }

    private int CheckHitDamage => (int)Math.Ceiling(CheckTotalDamage / (decimal)CheckHits);

    /// <summary>HpBase × players (dead ones too) × (1 + 0.5 × extra players) × (1 + 0.2 × attack turns he made).</summary>
    private int NewCheckMaxHp
    {
        get
        {
            decimal hpBase = HasAscension(AscensionLevel.ToughEnemies) ? CheckHpBaseAscension : CheckHpBase;
            var players = PlayerCount;
            return (int)Math.Ceiling(hpBase * players * (1m + CheckHpPerExtraPlayer * (players - 1)) * (1m + CheckHpPerAttack * AttackTurns));
        }
    }

    // ── Moves ────────────────────────────────────────────────────────────────

    private MoveState _summonBoss = null!;
    private MoveState _summonElite = null!;
    private MoveState _bigAttack = null!;
    private MoveState _defeated = null!;
    private Dictionary<BuffKind, MoveState> _buffs = null!;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        _summonBoss = new MoveState("SUMMON", SummonBossMove, new SummonIntent());
        _summonElite = new MoveState("SUMMON_ELITE", SummonEliteMove, new SummonIntent(), new DefendIntent());
        _bigAttack = new MoveState("BIG_ATTACK", BigAttackMove, new ArchitectAttackIntent(() => CheckHitDamage, () => CheckHits));
        _defeated = new MoveState("DEFEATED", DefeatedMove, new UnknownIntent());
        _buffs = new Dictionary<BuffKind, MoveState>
        {
            [BuffKind.Strength] = new("BUFF_STRENGTH", _ => BuffMove(BuffKind.Strength), new BuffIntent(), new DefendIntent()),
            [BuffKind.Block] = new("BUFF_BLOCK", _ => BuffMove(BuffKind.Block), new DefendIntent()),
            [BuffKind.Vigor] = new("BUFF_VIGOR", _ => BuffMove(BuffKind.Vigor), new BuffIntent(), new DefendIntent()),
            [BuffKind.HealPercent] = new("BUFF_HEAL", _ => BuffMove(BuffKind.HealPercent), new HealIntent(), new DefendIntent()),
            [BuffKind.Intensify] = new("BUFF_INTENSIFY", _ => BuffMove(BuffKind.Intensify), new BuffIntent(), new DefendIntent()),
            [BuffKind.Impatience] = new("BUFF_IMPATIENCE", _ => BuffMove(BuffKind.Impatience), new DebuffIntent(), new DefendIntent()),
        };

        var decide = new ConditionalBranchState("DECIDE");
        List<MonsterState> states = [_summonBoss, _summonElite, _bigAttack, _defeated, .. _buffs.Values, decide];
        foreach (var move in states.OfType<MoveState>())
        {
            var captured = move;
            decide.AddState(move, () => Decide() == captured);
            move.FollowUpState = decide;
        }
        _defeated.FollowUpState = _defeated;

        return new MonsterMoveStateMachine(states, _summonBoss);
    }

    private MoveState Decide() => Phase switch
    {
        FightPhase.Done => _defeated,
        FightPhase.Check => _bigAttack,
        FightPhase.NeedBoss => NextBossIndex < BossCycle.Count ? _summonBoss : _defeated,
        _ => _eliteNext && GroupsAlive < MaxGroupsAlive ? _summonElite : _buffs[BuffCycle[BuffIndex % BuffCycle.Count]],
    };

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        StrifeLayout.Reset();
        StrifeScores.CurrentRunDamage = 0;
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<ArchitectsDesign>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<FieldExperiment>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<MakeYourPoint>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<GrowingImpatience>(context, Creature, StartingCardLimit, Creature, null);
        if (PlayerCount > 1) await PowerCmd.Apply<BalanceInAllThings>(context, Creature, 1m, Creature, null);
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
    }

    public override async Task BeforeCombatStart()
    {
        if (Creature.CombatState is not { } combatState) return;
        foreach (var player in combatState.Players)
        {
            await Rings.Gain(new ThrowingPlayerChoiceContext(), player.Creature, StartingRings);
        }
        // Visual only: the players' emeralds circle around them until he takes them
        FightStarted?.Invoke(this);
    }

    /// <summary>
    /// Start of the first player turn (after the fight-start passives): he takes every emerald, with a random line.
    /// </summary>
    public override async Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (HasTakenEmeralds || side != CombatSide.Player || Creature.IsDead) return;
        HasTakenEmeralds = true;

        var line = RunRng.MonsterAi.NextInt(YoinkLineCount);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.YOINK_LINE.{line}"), Creature, VfxColor.DarkGray, VfxDuration.Long);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);

        Relics.ChaosEmeraldRelic.RefreshAll(combatState.Players);
        // Visual only: the emeralds fly from the players to his orbit (which then fills up), the Emerald wheel button flashes
        EmeraldsTaken?.Invoke(this);
        EmeraldWheelButtonFlash.Request();
    }

    // ── Summons ──────────────────────────────────────────────────────────────

    private async Task SummonBossMove(IReadOnlyList<Creature> _)
    {
        if (NextBossIndex >= BossCycle.Count)
        {
            Phase = FightPhase.Done;
            return;
        }
        var slot = BossCycle[NextBossIndex];
        NextBossIndex++;

        // A clean slate for each boss
        var debuffs = Creature.Powers.Where(p => p.Type == PowerType.Debuff).ToList();
        foreach (var debuff in debuffs) await PowerCmd.Remove(debuff);

        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (!CombatState.IsLiveCombat()) return;

        _bossColors ??= ShuffledColors();
        var color = _bossColors[(NextBossIndex - 1) % _bossColors.Count];
        // Safety net: always an emerald the players still miss
        if (!Seized.Contains(color) && Seized.Count > 0) color = ChaosEmeraldHelper.AllColors.First(Seized.Contains);

        // Stands back: the elites he summons next step in front of it. Its creatures get Perfected Design (ArchitectsDesign)
        List<Creature> group;
        SummoningBoss = true;
        try { group = await SummonEncounter(PickUnfoughtBoss(slot), 0, 2); }
        finally { SummoningBoss = false; }
        StartSummonPhase();

        if (Seized.Contains(color) && group.Count > 0)
        {
            _bossGroup = group;
            _bossColor = color;
            var context = new ThrowingPlayerChoiceContext();
            var bearer = group[0];
            // Colored before it's applied: its icon is picked when it shows up
            var marker = (EmeraldBearer)ModelDb.Power<EmeraldBearer>().ToMutable();
            marker.SetColor(color);
            await PowerCmd.Apply(context, marker, bearer, 1m, Creature, null);
            if (CombatState.Players.FirstOrDefault() is { } source)
            {
                await ChaosEmeraldHelper.ApplyChallenge(color, CombatState, source, context);
            }
            EmeraldGiven?.Invoke(this, color, bearer);
            EmeraldsChanged?.Invoke(this);
        }
    }

    private async Task SummonEliteMove(IReadOnlyList<Creature> _)
    {
        _eliteNext = false;
        await GainSelfBlock();
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (!CombatState.IsLiveCombat() || EliteCycle.Count == 0) return;
        var encounter = EliteCycle[NextEliteIndex % EliteCycle.Count]();
        NextEliteIndex++;
        await SummonEncounter(encounter, 1, 2);
    }

    /// <summary>Summons one encounter (as a group of the layout) and returns its creatures.</summary>
    private async Task<List<Creature>> SummonEncounter(EncounterModel encounter, int indexInLine, int lineSize)
    {
        var mutable = encounter.ToMutable();
        mutable.GenerateMonstersWithSlots(CombatState.RunState);
        var added = new List<Creature>();
        StrifeLayout.BeginGroup(mutable, indexInLine, lineSize);
        try
        {
            foreach (var (monster, slot) in mutable.MonstersWithSlots)
            {
                added.Add(await CreatureCmd.Add(monster, CombatState, CombatSide.Enemy, slot));
            }
        }
        finally
        {
            StrifeLayout.EndGroup();
        }
        (_groups ??= []).Add(added);
        return added;
    }

    private List<ChaosEmeraldColor> ShuffledColors()
    {
        var colors = ChaosEmeraldHelper.AllColors.ToList();
        for (var i = colors.Count - 1; i > 0; i--)
        {
            var j = RunRng.MonsterAi.NextInt(i + 1);
            (colors[i], colors[j]) = (colors[j], colors[i]);
        }
        return colors;
    }

    /// <summary>
    /// A boss of that slot's act that wasn't fought this run (nor already summoned in this fight). Falls back to the other
    /// variants of that act, then to any boss of the act.
    /// </summary>
    private EncounterModel PickUnfoughtBoss(BossSlot slot)
    {
        var runState = CombatState.RunState;
        var fought = runState.Acts.Take(3)
            .SelectMany(a => new[] { a.BossEncounter, a.HasSecondBoss ? a.SecondBossEncounter : null })
            .Where(e => e != null)
            .Select(e => e!.Id)
            .ToHashSet();
        _summonedBosses ??= [];
        var used = _summonedBosses;

        List<EncounterModel> primary;
        List<EncounterModel> variants;
        switch (slot)
        {
            case BossSlot.VisitedAct1:
            case BossSlot.OtherAct1:
            {
                var visitedId = runState.Acts.Count > 0 ? runState.Acts[0].Id : null;
                var visited = Act1Variants.FirstOrDefault(a => a.Id == visitedId) ?? Act1Variants[0];
                var act = slot == BossSlot.VisitedAct1 ? visited : Act1Variants.FirstOrDefault(a => a.Id != visited.Id) ?? visited;
                primary = act.AllBossEncounters.ToList();
                variants = Act1Variants.SelectMany(a => a.AllBossEncounters).ToList();
                break;
            }
            default:
            {
                var actIndex = slot == BossSlot.Act2 ? 1 : 2;
                primary = actIndex < runState.Acts.Count ? runState.Acts[actIndex].AllBossEncounters.ToList() : [];
                variants = ActsOfIndex(actIndex).SelectMany(a => a.AllBossEncounters).ToList();
                break;
            }
        }

        var pick = Pick(primary.Where(e => !fought.Contains(e.Id) && !used.Contains(e.Id)))
                   ?? Pick(variants.Where(e => !fought.Contains(e.Id) && !used.Contains(e.Id)))
                   ?? Pick(primary.Concat(variants).Where(e => !used.Contains(e.Id)))
                   ?? Pick(primary.Concat(variants))
                   ?? ModelDb.Encounter<MegaCrit.Sts2.Core.Models.Encounters.TheInsatiableBoss>();
        used.Add(pick.Id);
        return pick;

        EncounterModel? Pick(IEnumerable<EncounterModel> pool)
        {
            var list = pool.Where(CanBeSummoned).DistinctBy(e => e.Id).ToList();
            return list.Count == 0 ? null : RunRng.MonsterAi.NextItem(list);
        }
    }

    /// <summary>Called when one of his summons dies: the boss's emerald goes back to the players once its group is beaten.</summary>
    public async Task OnSummonDied()
    {
        if (_bossGroup != null && !_bossGroup.Any(IsStillFighting)) await GiveBackBossEmerald();
    }

    private async Task GiveBackBossEmerald()
    {
        if (_bossColor is not { } color) return;
        var bearer = _bossGroup?.FirstOrDefault();
        _bossColor = null;
        _bossGroup = null;
        _seized?.Remove(color);
        // Visual only: right away, so it flies to the players while the rest resolves
        EmeraldReturned?.Invoke(this, color, bearer);
        var context = new ThrowingPlayerChoiceContext();

        // The boss's Emerald Challenge ends with it
        foreach (var creature in CombatState.Creatures.ToList())
        {
            foreach (var challenge in creature.Powers.OfType<EmeraldChallengePower>().Where(c => c.Color == color).ToList())
            {
                await PowerCmd.Remove(challenge);
            }
            if (color == ChaosEmeraldColor.Red && creature.Side == CombatSide.Enemy && creature.GetPower<RitualPower>() is { } ritual)
            {
                if (ritual.Amount <= 1) await PowerCmd.Remove(ritual);
                else await PowerCmd.ModifyAmount(context, ritual, -1, null, null, silent: true);
            }
        }

        foreach (var player in CombatState.Players)
        {
            if (!ChaosEmeraldHelper.HeldColors(player).Contains(color))
            {
                await RelicCmd.Obtain(ChaosEmeraldHelper.SoloRelic(color).ToMutable(), player);
            }
            if (player.Creature.IsAlive) await EmeraldPassive.Apply(context, player.Creature, color);
        }
        Relics.ChaosEmeraldRelic.RefreshAll(CombatState.Players);
        // (The Emerald wheel button flashes when the emerald reaches the local player, see EmeraldOrbit)
        EmeraldsChanged?.Invoke(this);
    }

    // ── Buffs ────────────────────────────────────────────────────────────────

    private async Task GainSelfBlock()
    {
        await CreatureCmd.GainBlock(Creature, SelfBlockPerMove * PlayerCount, ValueProp.Move, null);
    }

    private async Task BuffMove(BuffKind kind)
    {
        BuffIndex++;
        _eliteNext = true;
        var context = new ThrowingPlayerChoiceContext();
        var value = BuffValue(kind, Tier);
        var summons = CombatState.GetTeammatesOf(Creature).Where(c => c != Creature && c.IsAlive).ToList();
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (kind != BuffKind.Block) await GainSelfBlock();

        switch (kind)
        {
            case BuffKind.Strength:
                // On him and every summon; later summons get SharedStrength when they join
                SharedStrength += value;
                await PowerCmd.Apply<StrengthPower>(context, Creature, value, Creature, null);
                foreach (var summon in summons) await PowerCmd.Apply<StrengthPower>(context, summon, value, Creature, null);
                break;
            case BuffKind.Vigor:
                await PowerCmd.Apply<VigorPower>(context, Creature, value, Creature, null);
                foreach (var summon in summons) await PowerCmd.Apply<VigorPower>(context, summon, value, Creature, null);
                break;
            case BuffKind.Block:
                // He gets his Block too, the buff's own on top of it
                await GainSelfBlock();
                var plating = PlatingValue(Tier);
                foreach (var summon in summons)
                {
                    await CreatureCmd.GainBlock(summon, value, ValueProp.Move, null);
                    if (plating > 0) await PowerCmd.Apply<PlatingPower>(context, summon, plating, Creature, null);
                }
                break;
            case BuffKind.HealPercent:
                foreach (var summon in summons) await CreatureCmd.Heal(summon, Math.Ceiling(summon.MaxHp * value / 100m));
                break;
            case BuffKind.Intensify:
                Tier++;
                break;
            case BuffKind.Impatience:
                if (Creature.GetPower<GrowingImpatience>() is { } impatience && impatience.Amount > MinimumCardLimit)
                {
                    await PowerCmd.ModifyAmount(context, impatience, -1, Creature, null);
                }
                break;
        }
    }

    // ── Health bar ───────────────────────────────────────────────────────────

    private void SetBar(int hp)
    {
        BarHp = hp;
        // Display first: the HP change refreshes the health bar
        Creature.HpDisplay = HpDisplay.Normal;
        Creature.SetMaxHpInternal(hp);
        Creature.SetCurrentHpInternal(hp);
        DamageChanged?.Invoke(this);
    }

    private void HideBar()
    {
        BarHp = 0;
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
        Creature.SetMaxHpInternal(InfiniteHp);
        Creature.SetCurrentHpInternal(InfiniteHp);
        DamageChanged?.Invoke(this);
    }

    private void StartSummonPhase()
    {
        Phase = FightPhase.Summons;
        _eliteNext = false;
        SetBar(NewCheckMaxHp * SummonPhaseHpMultiplier);
    }

    /// <summary>Make Your Point: his bar comes back, the players must empty it before he stops attacking.</summary>
    private void StartCheck()
    {
        Phase = FightPhase.Check;
        _attacksBeforeCheck = AttackTurns;
        _consecutiveAttacks = 0;
        Creature.GetPower<MakeYourPoint>()?.Trigger();
        SetBar(NewCheckMaxHp);
    }

    /// <summary>Unblocked damage he took (real damage only, already reduced by Field Experiment).</summary>
    public async Task OnBarDamaged(int unblocked)
    {
        if (!ShowsBar)
        {
            // Between phases his HP is infinite behind the scenes
            if (Creature.CurrentHp < Creature.MaxHp) Creature.SetCurrentHpInternal(Creature.MaxHp);
            return;
        }
        if (unblocked <= 0) return;

        BarHp = Math.Max(0, BarHp - unblocked);
        if (BarHp > 0)
        {
            Creature.SetCurrentHpInternal(BarHp);
            return;
        }

        if (Phase == FightPhase.Summons)
        {
            await BreakSummonPhase();
            return;
        }

        // DPS check broken: the next boss (or his defeat) right away
        Creature.GetPower<MakeYourPoint>()?.Trigger();
        Phase = NextBossIndex < BossCycle.Count ? FightPhase.NeedBoss : FightPhase.Done;
        HideBar();
        SetMoveImmediate(Decide());
    }

    /// <summary>Summon bar emptied: his summons vanish, he's stunned, then attacks until his bar is emptied again.</summary>
    private async Task BreakSummonPhase()
    {
        // The emerald a boss still carries goes back to the players
        if (_bossColor != null) await GiveBackBossEmerald();

        var summons = CombatState.GetTeammatesOf(Creature).Where(c => c != Creature && c.Side == Creature.Side).ToList();
        foreach (var summon in summons)
        {
            if (summon.IsAlive) await CreatureCmd.Escape(summon);
        }
        _groups?.Clear();

        var line = RunRng.MonsterAi.NextInt(BigAttackLineCount);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.BIG_ATTACK_LINE.{line}"), Creature, VfxColor.DarkGray, VfxDuration.Long);

        StartCheck();
        StrifeLayout.ArrangeDeferred();
        await CreatureCmd.Stun(Creature, "DECIDE");
    }

    /// <summary>Instakills (Doom, executes) empty what's left of his bar.</summary>
    public async Task OnInstakilled()
    {
        if (ShowsBar)
        {
            var remaining = Math.Max(1, BarHp);
            AddDamage(remaining);
            await OnBarDamaged(remaining);
        }
    }

    // ── Attacks ──────────────────────────────────────────────────────────────

    private async Task BigAttackMove(IReadOnlyList<Creature> _)
    {
        if (!InCheck) return;
        var hits = CheckHits;
        var damage = CheckHitDamage;
        AttackTurns++;
        _consecutiveAttacks++;
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(null);
    }

    private async Task DefeatedMove(IReadOnlyList<Creature> _)
    {
        // Silence from here to the end of the run (the FMOD act music stays off too)
        StrifeMusic.Silenced = true;
        StrifeMusic.Refresh();
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.DEFEATED.0"), Creature, VfxColor.Red, VfxDuration.Standard);
        await Cmd.Wait(2.2f);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.DEFEATED.1"), Creature, VfxColor.DarkGray, VfxDuration.Standard);
        await Cmd.Wait(2.2f);

        StrifeScores.MarkDefeated();
        if (Design is { } design) design.AllowDeath = true;
        await CreatureCmd.Kill(Creature, force: true);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        // Same states as the base game's Architect; he has no death animation, so he flinches instead
        var idle = new AnimState("idle_loop", isLooping: true);
        var attack = new AnimState("attack") { NextState = idle };
        var hurt = new AnimState("hurt") { NextState = idle };
        var dead = new AnimState("hurt");
        var animator = new CreatureAnimator(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Cast", attack);
        animator.AddAnyState("Hit", hurt);
        animator.AddAnyState("Dead", dead);
        return animator;
    }
}

/// <summary>The Architect's DPS-check attack: one total split between hits (shown as single when it's one hit).</summary>
public sealed class ArchitectAttackIntent : MultiAttackIntent
{
    public ArchitectAttackIntent(Func<decimal> damageCalc, Func<int> repeatCalc) : base(0, repeatCalc)
    {
        DamageCalc = damageCalc;
    }

    protected override LocString IntentLabelFormat =>
        new("intents", Repeats > 1 ? "FORMAT_DAMAGE_MULTI" : "FORMAT_DAMAGE_SINGLE");
}

/// <summary>
/// The Act 4 boss fight: the Architect alone (he summons the rest). The Architect's victory room as background.
/// It's entered through <see cref="StrifeArchitectIntro"/>, which plays his opening lines first.
/// </summary>
public sealed class StrifeArchitectEncounter() : CustomEncounterModel(RoomType.Boss)
{
    private const string ArchitectSlot = "architect";

    public override bool IsValidForAct(ActModel act) => false; // StrifeAct lists it itself

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<StrifeArchitect>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<StrifeArchitect>().ToMutable(), ArchitectSlot)];

    public override string? CustomScenePath => Path.Join(MainFile.ResPath, "scenes", "encounters", "strife_architect.tscn");

    /// <summary>
    /// The slots of the encounters he summoned, then the Architect (summons look for free slots in this list). Enemies act
    /// in slot order, so he's last: his summons take their turns before him.
    /// </summary>
    public override IReadOnlyList<string> Slots => [.. StrifeLayout.SummonedSlots, ArchitectSlot];

    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, MegaCrit.Sts2.Core.Random.Rng rng) =>
        new("the_architect_event_encounter", rng);

    public override string BossNodePath => Path.Join(MainFile.ResPath, "images", "map", "strife_architect_boss");

    // Placeholder art (MISSING_IMAGES.tsv)
    public override string? CustomRunHistoryIconPath => Path.Join(MainFile.ResPath, "images", "map", "strife_architect_boss.png");
    public override string? CustomRunHistoryIconOutlinePath => Path.Join(MainFile.ResPath, "images", "map", "strife_architect_boss_outline.png");

    // Rewards stay on: the rewards screen (empty after the last act's boss) is where "Proceed" leads to the ending
}
