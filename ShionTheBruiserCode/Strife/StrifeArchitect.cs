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
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using static ShionTheBruiser.ShionTheBruiserCode.Strife.StrifeConfig;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Act 4 Architect (reworked 2026-11-28, sped up 2026-12-01): the game's Architect sprite with an AI of 3 rounds.
/// <list type="bullet">
/// <item>The fight starts with every player's emeralds circling around them. Once the first turn starts (their passives
/// applied), he takes all 7 (a random "Yoink" line): the players keep their passives, but can't use their Bursts until
/// they win them back (<see cref="IsSeized"/>). The <see cref="StrifeConfig.ArchitectEmerald"/> goes on his staff (its
/// challenge is on him), the others circle around him.</item>
/// <item>Summon phase: he summons the round's boss (<see cref="StrifeConfig.BossCycle"/>) and gives it
/// <see cref="StrifeConfig.EmeraldsPerBoss"/> emeralds (their challenges are on while it fights, see <see cref="EmeraldBearer"/>);
/// they're shown in the middle of the room. Then he defends every turn (from the 2nd round, every other turn he summons an
/// elite instead), and every <see cref="StrifeConfig.EmeraldPowerEveryTurns"/>th turn the boss's Emerald Challenges gain a stack
/// (<see cref="EmeraldPowerIntent"/>). His health bar shows up from the turn after the summon (<see cref="StrifeConfig.SummonBarHp"/>); he
/// takes <see cref="StrifeConfig.DamageTakenWhileSummons"/> damage while his summons fight (<see cref="FieldExperiment"/>).</item>
/// <item>The boss beaten or that bar emptied: his summons vanish, the boss's emeralds go back to the players, his bar
/// disappears and he powers up next (<see cref="StrifeConfig.AngryStrength"/>), with his angry bar
/// (<see cref="StrifeConfig.AngryBarHp"/>). Then he attacks every turn with one more hit each time.</item>
/// <item>Angry bar emptied: he's stunned and loses that Strength (the first time, the players also take the emerald on his
/// staff). His stunned turn blasts away every player's Rings; then the next round. After the 3rd round, he's defeated.</item>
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
        /// <summary>His next move summons the next boss (fight start, or after his stunned turn).</summary>
        NeedBoss,
        /// <summary>A boss was summoned: he defends (and summons elites) until it's beaten or his bar is emptied.</summary>
        Summons,
        /// <summary>The boss is gone: his next move powers him up.</summary>
        PowerUp,
        /// <summary>He attacks every turn until his angry bar is emptied.</summary>
        Angry,
        /// <summary>Every round went through: he's "defeated" on his next move.</summary>
        Done,
    }

    public FightPhase Phase { get; private set; } = FightPhase.NeedBoss;

    /// <summary>Next boss of <see cref="StrifeConfig.BossCycle"/> (the current round is the one before).</summary>
    public int NextBossIndex { get; private set; }

    /// <summary>The current round (0-based): the index of the last boss he summoned.</summary>
    public int Round => Math.Max(0, NextBossIndex - 1);

    /// <summary>Next elite of <see cref="StrifeConfig.EliteCycle"/>.</summary>
    public int NextEliteIndex { get; private set; }

    /// <summary>Moves he made in the current summon phase after summoning the boss (defends and elite summons).</summary>
    private int _summonTurns;

    /// <summary>Hits of his next angry attack.</summary>
    public int AngryHits { get; private set; } = AngryStartingHits;

    /// <summary>Strength his current power-up gave him (he loses it when his angry bar is emptied).</summary>
    private int _angryStrength;

    /// <summary>His health bar is shown (summon phase or angry phase).</summary>
    public bool ShowsBar => Phase is FightPhase.Summons or FightPhase.Angry;

    /// <summary>What's left of his current health bar.</summary>
    public int BarHp { get; private set; }

    /// <summary>Damage taken this fight (his score).</summary>
    public long TotalDamage { get; private set; }

    private List<ModelId>? _summonedBosses;

    /// <summary>The order the emeralds are handed to his bosses (shuffled on his first summon; not the one on his staff).</summary>
    private List<ChaosEmeraldColor>? _colorOrder;
    private int _nextColor;

    /// <summary>Emeralds the players don't have back yet. Created on first use (see GrowingImpatience).</summary>
    private HashSet<ChaosEmeraldColor>? _seized;

    /// <summary>He took the emeralds (start of the first player turn). Before that, they still circle the players.</summary>
    public bool HasTakenEmeralds { get; private set; }

    /// <summary>The boss of the current round (all of its encounter's creatures) and the emeralds it carries.</summary>
    private List<Creature>? _bossGroup;
    private List<ChaosEmeraldColor>? _bossColors;

    /// <summary>Summoned groups (one per encounter) that are still in the fight.</summary>
    private List<List<Creature>>? _groups;

    public event Action<StrifeArchitect>? DamageChanged;

    /// <summary>Visual only: the fight started, the players' emeralds circle around them.</summary>
    public static event Action<StrifeArchitect>? FightStarted;

    /// <summary>Visual only: he takes every emerald from the players (start of the first turn).</summary>
    public static event Action<StrifeArchitect>? EmeraldsTaken;

    /// <summary>Visual only: an emerald left his orbit (given to a boss) or came back to the players.</summary>
    public static event Action<StrifeArchitect>? EmeraldsChanged;

    /// <summary>Visual only: an emerald leaves his orbit for the middle of the room, given to that boss (see <see cref="EmeraldOrbit"/>).</summary>
    public static event Action<StrifeArchitect, ChaosEmeraldColor, Creature>? EmeraldGiven;

    /// <summary>
    /// Visual only: an emerald won back flies to the players, from the middle of the room (a boss's) or from his staff
    /// (<paramref name="from"/> is him then).
    /// </summary>
    public static event Action<StrifeArchitect, ChaosEmeraldColor, Creature?>? EmeraldReturned;

    /// <summary>True while a boss encounter's creatures are being added (they get <see cref="PerfectedDesign"/>).</summary>
    public bool SummoningBoss { get; private set; }

    public IReadOnlySet<ChaosEmeraldColor> Seized => _seized ??= [.. ChaosEmeraldHelper.AllColors];

    /// <summary>The emerald on his staff, while he still holds it.</summary>
    public ChaosEmeraldColor? StaffEmerald => HasTakenEmeralds && Seized.Contains(ArchitectEmerald) ? ArchitectEmerald : null;

    /// <summary>The emeralds the current boss carries (shown in the middle of the room).</summary>
    public IEnumerable<ChaosEmeraldColor> CenterEmeralds => HasTakenEmeralds && _bossColors != null ? _bossColors.Where(Seized.Contains) : [];

    /// <summary>Emeralds still circling around him (taken, seized, not on his staff nor carried by a boss right now).</summary>
    public IEnumerable<ChaosEmeraldColor> OrbitingEmeralds => HasTakenEmeralds
        ? Seized.Where(c => c != StaffEmerald && !(_bossColors?.Contains(c) ?? false))
        : [];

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

    private int PlayerCount
    {
        get
        {
            try { return Math.Max(1, CombatState.Players.Count); }
            catch (InvalidOperationException) { return 1; }
            catch (NullReferenceException) { return 1; }
        }
    }

    /// <summary>A health bar for this many players (dead ones too): × players × (1 + 0.5 × extra players).</summary>
    private int ScaledBar(int hp)
    {
        var players = PlayerCount;
        return (int)Math.Ceiling(hp * players * (1m + BarHpPerExtraPlayer * (players - 1)));
    }

    private static T ForRound<T>(IReadOnlyList<T> values, int round) => values[Math.Clamp(round, 0, values.Count - 1)];

    // ── Moves ────────────────────────────────────────────────────────────────

    private const string DecideId = "DECIDE";

    private MoveState _summonBoss = null!;
    private MoveState _defend = null!;
    private MoveState _summonElite = null!;
    private MoveState _defendEmpowered = null!;
    private MoveState _summonEliteEmpowered = null!;
    private MoveState _powerUp = null!;
    private MoveState _angryAttack = null!;
    private MoveState _defeated = null!;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        _summonBoss = new MoveState("SUMMON", SummonBossMove, new SummonIntent(), new DefendIntent());
        _defend = new MoveState("DEFEND", DefendMove, new DefendIntent());
        _summonElite = new MoveState("SUMMON_ELITE", SummonEliteMove, new SummonIntent());
        _defendEmpowered = new MoveState("DEFEND_EMERALD_POWER", DefendEmpoweredMove, new DefendIntent(), new EmeraldPowerIntent());
        _summonEliteEmpowered = new MoveState("SUMMON_ELITE_EMERALD_POWER", SummonEliteEmpoweredMove, new SummonIntent(), new EmeraldPowerIntent());
        _powerUp = new MoveState("POWER_UP", PowerUpMove, new BuffIntent());
        _angryAttack = new MoveState("ANGRY_ATTACK", AngryAttackMove, new ArchitectAttackIntent(() => AngryHitDamage, () => AngryHits));
        _defeated = new MoveState("DEFEATED", DefeatedMove, new UnknownIntent());

        var decide = new ConditionalBranchState(DecideId);
        List<MonsterState> states = [_summonBoss, _defend, _summonElite, _defendEmpowered, _summonEliteEmpowered, _powerUp, _angryAttack, _defeated, decide];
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
        FightPhase.NeedBoss => NextBossIndex < BossCycle.Count ? _summonBoss : _defeated,
        FightPhase.PowerUp => _powerUp,
        FightPhase.Angry => _angryAttack,
        _ => (EliteTurn, EmeraldPowerTurn) switch
        {
            (true, true) => _summonEliteEmpowered,
            (true, false) => _summonElite,
            (false, true) => _defendEmpowered,
            _ => _defend,
        },
    };

    /// <summary>
    /// Every <see cref="StrifeConfig.EmeraldPowerEveryTurns"/>th turn of a summon phase (on top of his defend or elite
    /// summon), while the boss still carries emeralds.
    /// </summary>
    private bool EmeraldPowerTurn => EmeraldPowerEveryTurns > 0 && (_summonTurns + 1) % EmeraldPowerEveryTurns == 0
                                     && (_bossColors?.Any(Seized.Contains) ?? false);

    /// <summary>From <see cref="StrifeConfig.ElitesFromRound"/>, every other turn of a summon phase is an elite summon.</summary>
    private bool EliteTurn => Round >= ElitesFromRound && EliteCycle.Count > 0
                              && (_summonTurns + 1) % EliteEveryTurns == 0 && GroupsAlive < MaxGroupsAlive;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        StrifeLayout.Reset();
        StrifeScores.CurrentRunDamage = 0;
        StrifeScores.MarkFaced();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<ArchitectsDesign>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<FieldExperiment>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<MakeYourPoint>(context, Creature, 1m, Creature, null);
        var cardLimit = StartingCardLimit + CombatState.RunState.AscensionLevel * ImpatienceLimitPerAscension;
        await PowerCmd.Apply<GrowingImpatience>(context, Creature, cardLimit, Creature, null);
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
    /// Start of the first player turn (after the fight-start passives): he takes every emerald, with a random line. The
    /// one on his staff puts its challenge on him.
    /// </summary>
    public override async Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (HasTakenEmeralds || side != CombatSide.Player || Creature.IsDead) return;
        HasTakenEmeralds = true;

        var line = RunRng.MonsterAi.NextInt(YoinkLineCount);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.YOINK_LINE.{line}"), Creature, VfxColor.DarkGray, VfxDuration.Long);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);

        await ApplyStaffChallenge();

        Relics.ChaosEmeraldRelic.RefreshAll(combatState.Players);
        // Visual only: the emeralds fly from the players to him (orbit and staff), the Emerald wheel button flashes
        EmeraldsTaken?.Invoke(this);
        EmeraldWheelButtonFlash.Request();
    }

    /// <summary>The emerald on his staff: its challenge is on him (Red: Ritual), with the Emerald Bearer marker.</summary>
    private async Task ApplyStaffChallenge()
    {
        if (StaffEmerald is not { } color) return;
        var context = new ThrowingPlayerChoiceContext();
        var marker = (EmeraldBearer)ModelDb.Power<EmeraldBearer>().ToMutable();
        marker.SetColors([color], onArchitect: true);
        await PowerCmd.Apply(context, marker, Creature, 1m, Creature, null);
        if (color == ChaosEmeraldColor.Red)
        {
            // Red challenge visuals (aura, 💢), visual marker only
            Visuals.EmeraldChallengeVfx.MarkRed(Creature);
            await PowerCmd.Apply<RitualPower>(context, Creature, 1m, Creature, null);
        }
        else if (CombatState.Players.FirstOrDefault() is { } source) await ChaosEmeraldHelper.ApplyChallenge(color, CombatState, source, context);
    }

    // ── Summons ──────────────────────────────────────────────────────────────

    private async Task SummonBossMove(IReadOnlyList<Creature> _)
    {
        if (NextBossIndex >= BossCycle.Count)
        {
            Phase = FightPhase.Done;
            return;
        }
        var round = NextBossIndex;
        var slot = BossCycle[round];
        NextBossIndex++;

        // A clean slate for each boss
        var debuffs = Creature.Powers.Where(p => p.Type == PowerType.Debuff).ToList();
        foreach (var debuff in debuffs) await PowerCmd.Remove(debuff);

        await GainSelfBlock();
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (!CombatState.IsLiveCombat()) return;

        var colors = TakeBossColors(round);
        MainFile.Logger.Info($"[Strife] Round {round}: boss carries {colors.Count} emerald(s): {string.Join(", ", colors)} (seized: {string.Join(", ", Seized)})"); //todo : remove debug log

        // Stands back: the elites he summons next step in front of it. Its creatures get Perfected Design (ArchitectsDesign)
        List<Creature> group;
        SummoningBoss = true;
        try { group = await SummonEncounter(PickUnfoughtBoss(slot), 0, 2); }
        finally { SummoningBoss = false; }
        StartSummonPhase();

        _bossGroup = group;
        if (colors.Count == 0 || group.Count == 0) return;
        _bossColors = colors;
        var context = new ThrowingPlayerChoiceContext();
        // The main boss of its encounter (The Kin's priest, not a follower): the one with the most HP
        var bearer = group.Where(c => c.IsAlive).MaxBy(c => c.MaxHp) ?? group[0];
        // Colored before it's applied: its icon is picked when it shows up
        var marker = (EmeraldBearer)ModelDb.Power<EmeraldBearer>().ToMutable();
        marker.SetColors(colors, onArchitect: false);
        await PowerCmd.Apply(context, marker, bearer, colors.Count, Creature, null);
        foreach (var color in colors)
        {
            if (CombatState.Players.FirstOrDefault() is { } source)
            {
                await ChaosEmeraldHelper.ApplyChallenge(color, CombatState, source, context);
            }
            EmeraldGiven?.Invoke(this, color, bearer);
            MainFile.Logger.Info($"[Strife] Applied the {color} challenge"); //todo : remove debug log
        }
        foreach (var player in CombatState.Players) //todo : remove debug log
        {
            var challenges = player.Creature.Powers.OfType<EmeraldChallengePower>().Select(c => $"{c.Color}x{c.Amount}");
            MainFile.Logger.Info($"[Strife] Player challenges after the summon: {string.Join(", ", challenges)}");
        }
        EmeraldsChanged?.Invoke(this);
    }

    /// <summary>The next emeralds of the shuffled order the players still miss (never the one on his staff).</summary>
    private List<ChaosEmeraldColor> TakeBossColors(int round)
    {
        if (_colorOrder == null)
        {
            // The first boss always carries the FirstBossEmerald; the others come in a random order
            _colorOrder = Shuffled(ChaosEmeraldHelper.AllColors.Where(c => c != ArchitectEmerald && c != FirstBossEmerald));
            if (FirstBossEmerald != ArchitectEmerald) _colorOrder.Insert(0, FirstBossEmerald);
        }
        var count = round < EmeraldsPerBoss.Count ? EmeraldsPerBoss[round] : 0;
        var colors = new List<ChaosEmeraldColor>();
        while (colors.Count < count && _nextColor < _colorOrder.Count)
        {
            var color = _colorOrder[_nextColor++];
            if (Seized.Contains(color)) colors.Add(color);
        }
        // Safety net: any other emerald the players still miss
        foreach (var color in ChaosEmeraldHelper.AllColors)
        {
            if (colors.Count >= count) break;
            if (color != ArchitectEmerald && Seized.Contains(color) && !colors.Contains(color)) colors.Add(color);
        }
        return colors;
    }

    private async Task DefendMove(IReadOnlyList<Creature> _)
    {
        _summonTurns++;
        await GainSelfBlock();
    }

    private async Task DefendEmpoweredMove(IReadOnlyList<Creature> targets)
    {
        await DefendMove(targets);
        await EmeraldPowerMove();
    }

    private async Task SummonEliteEmpoweredMove(IReadOnlyList<Creature> targets)
    {
        await SummonEliteMove(targets);
        await EmeraldPowerMove();
    }

    /// <summary>
    /// Emerald Power: each Emerald Challenge of the emeralds the current boss carries gains 1 stack (on players, or on
    /// enemies for Purple). Red's challenge (Ritual) gains 1 on his summons that have it, not on him.
    /// </summary>
    private async Task EmeraldPowerMove()
    {
        if (!CombatState.IsLiveCombat() || Phase != FightPhase.Summons || _bossColors == null) return;
        var colors = _bossColors.Where(Seized.Contains).ToList();
        if (colors.Count == 0) return;
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.3f);
        var context = new ThrowingPlayerChoiceContext();
        foreach (var color in colors)
        {
            if (color == ChaosEmeraldColor.Red)
            {
                foreach (var summon in CombatState.Enemies.Where(e => e != Creature && e.IsAlive && e.HasPower<RitualPower>()).ToList())
                {
                    await PowerCmd.Apply<RitualPower>(context, summon, EmeraldPowerStacks, Creature, null);
                }
                continue;
            }
            foreach (var creature in CombatState.Creatures.Where(c => c.IsAlive).ToList())
            {
                foreach (var challenge in creature.Powers.OfType<EmeraldChallengePower>().Where(c => c.Color == color).ToList())
                {
                    await PowerCmd.ModifyAmount(context, challenge, EmeraldPowerStacks, Creature, null);
                }
            }
        }
    }

    private async Task SummonEliteMove(IReadOnlyList<Creature> _)
    {
        _summonTurns++;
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

    private List<ChaosEmeraldColor> Shuffled(IEnumerable<ChaosEmeraldColor> source)
    {
        var colors = source.ToList();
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

    /// <summary>Called when one of his summons dies: the summon phase ends once the boss's group is beaten.</summary>
    public async Task OnSummonDied()
    {
        await KillLeaderlessMinions();
        if (Phase == FightPhase.Summons && _bossGroup != null && !_bossGroup.Any(c => IsMainSummon(c) && IsStillFighting(c))) await EndSummonPhase();
    }

    /// <summary>
    /// A main enemy of one of his summoned encounters (Waterfall Giant, The Kin's priest), not one of its minions.
    /// <see cref="Creature.IsPrimaryEnemy"/> can't tell: Perfected Design (<see cref="ArchitectsDesign"/>) gives every summon
    /// his own Minion. The encounter's real minions got theirs first (from their AfterAddedToRoom) or from another power,
    /// and creatures spawned mid-fight (eggs, bots) belong to no group.
    /// </summary>
    private bool IsMainSummon(Creature creature) =>
        _groups != null && _groups.Any(g => g.Contains(creature))
                        && !creature.Powers.Any(p => p.OwnerIsSecondaryEnemy && !(p is MinionPower && p.Applier == Creature));

    /// <summary>
    /// The base game kills an encounter's minions (Torch Head Amalgam, Kin Followers...) once only minions are left, but he
    /// is a primary enemy so that never happens here: a summoned group's minions die once none of its main enemies is still
    /// fighting. Minions spawned mid-fight (in no group) die once no summoned main enemy is left.
    /// </summary>
    private async Task KillLeaderlessMinions()
    {
        if (_groups == null) return;
        var summons = CombatState.GetTeammatesOf(Creature).Where(c => c != Creature).ToList();
        var toKill = new List<Creature>();
        foreach (var group in _groups)
        {
            if (group.Any(c => IsMainSummon(c) && IsStillFighting(c))) continue;
            toKill.AddRange(group.Where(c => c.IsAlive && !IsMainSummon(c)));
        }
        if (!summons.Any(c => IsMainSummon(c) && IsStillFighting(c)))
        {
            toKill.AddRange(summons.Where(c => c.IsAlive && !_groups.Any(g => g.Contains(c))));
        }

        // One at a time: each death comes back here and may end the summon phase (which makes the rest escape)
        foreach (var minion in toKill.Distinct().ToList())
        {
            if (minion.IsAlive && CombatState.Enemies.Contains(minion)) await CreatureCmd.Kill(minion);
        }
    }

    /// <summary>The current boss's emeralds go back to the players (its challenges end with it).</summary>
    private async Task GiveBackBossEmeralds()
    {
        var colors = _bossColors?.Where(Seized.Contains).ToList() ?? [];
        var bearer = _bossGroup?.Where(c => c.HasPower<EmeraldBearer>()).FirstOrDefault() ?? _bossGroup?.FirstOrDefault();
        _bossColors = null;
        foreach (var color in colors) await GiveEmeraldBack(color, bearer);
    }

    /// <summary>Gives that emerald back to every player: its challenges end, they get its relic and passive.</summary>
    private async Task GiveEmeraldBack(ChaosEmeraldColor color, Creature? from)
    {
        if (!(_seized?.Remove(color) ?? false)) return;
        MainFile.Logger.Info($"[Strife] {color} emerald given back (from {from?.Monster?.Id.Entry ?? "?"})"); //todo : remove debug log
        // Visual only: right away, so it flies to the players while the rest resolves
        EmeraldReturned?.Invoke(this, color, from);
        var context = new ThrowingPlayerChoiceContext();

        foreach (var creature in CombatState.Creatures.ToList())
        {
            foreach (var challenge in creature.Powers.OfType<EmeraldChallengePower>().Where(c => c.Color == color).ToList())
            {
                await PowerCmd.Remove(challenge);
            }
        }
        if (color == ChaosEmeraldColor.Red && Creature.GetPower<RitualPower>() is { } ritual)
        {
            if (ritual.Amount <= 1) await PowerCmd.Remove(ritual);
            else await PowerCmd.ModifyAmount(context, ritual, -1, null, null, silent: true);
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

    private async Task GainSelfBlock()
    {
        await CreatureCmd.GainBlock(Creature, SelfBlockPerMove * PlayerCount, ValueProp.Move, null);
    }

    /// <summary>Growing Impatience strikes: one of his impatient lines (real game path, so the shared RNG is fine).</summary>
    public void SayImpatienceLine() => Say("IMPATIENCE_LINE", ImpatienceLineCount);

    private void Say(string key, int count) =>
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.{key}.{RunRng.MonsterAi.NextInt(count)}"), Creature,
            VfxColor.DarkGray, VfxDuration.Long);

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
        _summonTurns = 0;
        SetBar(ScaledBar(SummonBarHp));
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

        if (Phase == FightPhase.Summons) await EndSummonPhase();
        else await BreakAngryPhase();
    }

    /// <summary>The boss is beaten or his summon bar emptied: his summons vanish and drop their emeralds, he'll power up.</summary>
    private async Task EndSummonPhase()
    {
        if (Phase != FightPhase.Summons) return;
        Phase = FightPhase.PowerUp;
        HideBar();

        await GiveBackBossEmeralds();
        var summons = CombatState.GetTeammatesOf(Creature).Where(c => c != Creature && c.Side == Creature.Side).ToList();
        foreach (var summon in summons)
        {
            if (summon.IsAlive) await CreatureCmd.Escape(summon);
        }
        _groups?.Clear();
        _bossGroup = null;

        Say("BOSS_BEATEN_LINE", BossBeatenLineCount);
        StrifeLayout.ArrangeDeferred();
        SetMoveImmediate(_powerUp);
    }

    /// <summary>He's very angry: Strength, his angry bar, and attacks from his next turn on.</summary>
    private async Task PowerUpMove(IReadOnlyList<Creature> _)
    {
        if (Phase != FightPhase.PowerUp) return;
        Say("POWER_UP_LINE", PowerUpLineCount);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);

        _angryStrength = ForRound(AngryStrength, Round);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, _angryStrength, Creature, null);

        Phase = FightPhase.Angry;
        AngryHits = AngryStartingHits;
        Creature.GetPower<MakeYourPoint>()?.Trigger();
        SetBar(ScaledBar(ForRound(AngryBarHp, Round)));
    }

    /// <summary>Angry bar emptied: stunned, he loses his power-up's Strength (and the emerald on his staff the first time).</summary>
    private async Task BreakAngryPhase()
    {
        if (Phase != FightPhase.Angry) return;
        Phase = NextBossIndex < BossCycle.Count ? FightPhase.NeedBoss : FightPhase.Done;
        Creature.GetPower<MakeYourPoint>()?.Trigger();
        HideBar();

        var context = new ThrowingPlayerChoiceContext();
        if (_angryStrength > 0)
        {
            await PowerCmd.Apply<StrengthPower>(context, Creature, -_angryStrength, Creature, null);
            _angryStrength = 0;
        }

        if (StaffEmerald is { } staff)
        {
            if (Creature.GetPower<EmeraldBearer>() is { } marker) await PowerCmd.Remove(marker);
            await GiveEmeraldBack(staff, Creature);
            Say("EMERALD_LOST_LINE", EmeraldLostLineCount);
        }

        if (Phase == FightPhase.Done)
        {
            // Stunned one last time: he opens a portal and sends the players home
            await CreatureCmd.Stun(Creature, DefeatedMove, DecideId);
            return;
        }

        // Stunned, but his stunned turn still blasts away the players' Rings (CreatureCmd.Stun with a debuff intent too)
        var stunned = new MoveState("STUNNED", StunnedBlastMove, new StunIntent(), new DebuffIntent())
        {
            FollowUpStateId = DecideId,
            MustPerformOnceBeforeTransitioning = true,
        };
        SetMoveImmediate(stunned);
    }

    /// <summary>His stunned turn after an angry bar: every player loses all their Rings.</summary>
    private async Task StunnedBlastMove(IReadOnlyList<Creature> _)
    {
        // Visual only: the game's stun stars (as in CreatureCmd.Stun)
        if (NStunnedVfx.Create(Creature) is { } vfx && Creature.GetVfxContainer() is Godot.Node container)
        {
            Godot.Callable.From(() => container.AddChildSafely(vfx)).CallDeferred();
        }
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
        foreach (var player in CombatState.Players)
        {
            if (player.Creature.GetPower<Rings>() is not { } rings) continue;
            RingScatter.Play(player.Creature, rings.Amount);
            await PowerCmd.Remove(rings);
        }
        await Cmd.Wait(0.4f);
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

    private async Task AngryAttackMove(IReadOnlyList<Creature> _)
    {
        if (Phase != FightPhase.Angry) return;
        var hits = AngryHits;
        AngryHits += AngryExtraHitsPerTurn;
        await DamageCmd.Attack(AngryHitDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(null);
    }

    private async Task DefeatedMove(IReadOnlyList<Creature> _)
    {
        if (Design is { AllowDeath: true }) return;
        // Silence from here to the end of the run (the FMOD act music stays off too)
        StrifeMusic.Silenced = true;
        StrifeMusic.Refresh();
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.DEFEATED.0"), Creature, VfxColor.Red, VfxDuration.Standard);
        await Cmd.Wait(2.2f);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.DEFEATED.1"), Creature, VfxColor.DarkGray, VfxDuration.Standard);
        await Cmd.Wait(2.2f);

        StrifeScores.MarkDefeated(StrifeRun.State);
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

    /// <summary>Zoomed out (since 2026-12-01): room for him behind and to the right of his summons.</summary>
    public override float GetCameraScaling() => 0.75f; //todo : choose value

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
