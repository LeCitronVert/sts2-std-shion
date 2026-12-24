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
/// The Act 4 Architect (reworked 2026-11-28, sped up 2026-12-01, Ring bars 2026-12-08): the game's Architect sprite with an
/// AI of 3 rounds and a final phase.
/// <list type="bullet">
/// <item>The fight starts with every player's emeralds circling around them. Once the first turn starts (their passives
/// applied), he takes all 7 (a random "Yoink" line): the players keep their passives, but can't use their Bursts until
/// they win them back (<see cref="IsSeized"/>). His staff emeralds (<see cref="StrifeConfig.StaffEmeraldsPerRound"/>, Red
/// first) put their challenges on; the others circle around him.</item>
/// <item>His health bar is a Ring bar (<see cref="StrifeConfig.RingBars"/>): how many Rings the players must steal. His real
/// HP is infinite, so damage numbers and on-hit effects see the full damage. While he doesn't intend to attack,
/// <see cref="AncientsPower"/> makes a hit (or debuff) steal only its number of digits (<see cref="RingsStolenBy"/>).</item>
/// <item>Each round: he summons the round's boss (<see cref="StrifeConfig.BossCycle"/>) carrying 1 emerald, then alternates
/// "boss +<see cref="StrifeConfig.BossStrengthBuff"/> Strength" and "Emerald Power + an elite of the boss's act". The boss
/// beaten: its emerald goes back, he powers up (<see cref="StrifeConfig.AngryStrength"/>, kept for good) and attacks with
/// one more hit every turn.</item>
/// <item>Bar emptied: shockwave (<see cref="Shockwave"/>). His staff emeralds go back, every player loses all Rings, his
/// summons die (a boss still alive gives him its round's Strength), he takes the next staff emeralds, refills his bar
/// and summons the next boss.</item>
/// <item>The 3rd bar emptied: every emerald is back, no more bar; he gains <see cref="StrifeConfig.FinalStrength"/> and
/// attacks forever, but every player gets <see cref="StrifeTodo1"/>. A played Finish This ends the fight
/// (<see cref="StrifeFinale"/>).</item>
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
        /// <summary>His next move summons the round's boss (fight start, or after a shockwave).</summary>
        NeedBoss,
        /// <summary>A boss was summoned: he buffs it, empowers its emerald and summons elites until it's beaten.</summary>
        Summons,
        /// <summary>The boss is gone: his next move powers him up.</summary>
        PowerUp,
        /// <summary>He attacks every turn until his Ring bar is emptied.</summary>
        Angry,
        /// <summary>His bar was emptied and the shockwave is resolving.</summary>
        Shockwave,
        /// <summary>His 3rd bar is emptied: his next move gives him <see cref="StrifeConfig.FinalStrength"/>.</summary>
        FinalPowerUp,
        /// <summary>No more bar: he attacks forever, until a player plays their Finish This.</summary>
        Final,
    }

    public FightPhase Phase { get; private set; } = FightPhase.NeedBoss;

    /// <summary>The current round (0-based): the index of his current Ring bar and of the boss he summons next/fights with.</summary>
    public int Round { get; private set; }

    /// <summary>Moves he made in the current summon phase after summoning the boss.</summary>
    private int _summonTurns;

    /// <summary>The current round's power-up Strength was already given (by his power-up, or the boss dying in a shockwave).</summary>
    private bool _roundStrengthGiven;

    /// <summary>Hits of his next angry attack.</summary>
    public int AngryHits { get; private set; } = AngryStartingHits;

    /// <summary>His Ring bar is shown (every round; not in the final phase).</summary>
    public bool ShowsBar => BarMax > 0;

    /// <summary>The Finish This phase (his 3rd bar emptied): its own music, no bar.</summary>
    public bool InFinishPhase => Phase is FightPhase.FinalPowerUp or FightPhase.Final;

    /// <summary>Rings left on his current bar.</summary>
    public int BarHp { get; private set; }

    /// <summary>His current bar's size (0 when there's none).</summary>
    public int BarMax { get; private set; }

    /// <summary>Damage taken this fight (his score, and what the finale deals).</summary>
    public long TotalDamage { get; private set; }

    private List<ModelId>? _summonedBosses;
    private List<ModelId>? _summonedElites;

    /// <summary>The order the emeralds are handed out (shuffled on first use; never the first staff one).</summary>
    private List<ChaosEmeraldColor>? _colorOrder;
    private int _nextColor;

    /// <summary>Emeralds the players don't have back yet. Created on first use (see GrowingImpatience).</summary>
    private HashSet<ChaosEmeraldColor>? _seized;

    /// <summary>He took the emeralds (start of the first player turn). Before that, they still circle the players.</summary>
    public bool HasTakenEmeralds { get; private set; }

    /// <summary>The emeralds on his staff this round (their challenges are on).</summary>
    private List<ChaosEmeraldColor> _staff = [ArchitectEmerald];

    /// <summary>The boss of the current round (all of its encounter's creatures), its act and the emeralds it carries.</summary>
    private List<Creature>? _bossGroup;
    private BossSlot _bossSlot;
    private List<ChaosEmeraldColor>? _bossColors;

    /// <summary>Summoned groups (one per encounter) that are still in the fight.</summary>
    private List<List<Creature>>? _groups;

    public event Action<StrifeArchitect>? DamageChanged;

    /// <summary>Visual only: the fight started, the players' emeralds circle around them.</summary>
    public static event Action<StrifeArchitect>? FightStarted;

    /// <summary>Visual only: he takes every emerald from the players (start of the first turn).</summary>
    public static event Action<StrifeArchitect>? EmeraldsTaken;

    /// <summary>Visual only: an emerald left his orbit (given to a boss or his staff) or came back to the players.</summary>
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

    /// <summary>The emeralds on his staff, while he still holds them.</summary>
    public IReadOnlyList<ChaosEmeraldColor> StaffEmeralds => HasTakenEmeralds ? _staff.Where(Seized.Contains).ToList() : [];

    /// <summary>The emeralds the current boss carries (shown in the middle of the room).</summary>
    public IEnumerable<ChaosEmeraldColor> CenterEmeralds => HasTakenEmeralds && _bossColors != null ? _bossColors.Where(Seized.Contains) : [];

    /// <summary>Emeralds still circling around him (taken, seized, not on his staff nor carried by a boss right now).</summary>
    public IEnumerable<ChaosEmeraldColor> OrbitingEmeralds => HasTakenEmeralds
        ? Seized.Where(c => !_staff.Contains(c) && !(_bossColors?.Contains(c) ?? false))
        : [];

    public void AddDamage(int amount)
    {
        if (amount <= 0) return;
        TotalDamage += amount;
        StrifeScores.CurrentRunDamage = TotalDamage;
        DamageChanged?.Invoke(this);
    }

    /// <summary>
    /// Ancient's Power: how many Rings that much damage (or that many debuff stacks) steals off his bar. All of it while
    /// he intends to attack; otherwise its number of digits (0 → 0, 1-9 → 1, 10-99 → 2...). Pure: also used by previews.
    /// </summary>
    public int RingsStolenBy(int amount)
    {
        if (amount <= 0) return 0;
        if (IntendsToAttack) return amount;
        return (int)Math.Floor(Math.Log10(amount)) + 1;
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

    /// <summary>A bar for this many players (dead ones too): × players × (1 + 0.5 × extra players).</summary>
    private int ScaledBar(int hp)
    {
        var players = PlayerCount;
        return (int)Math.Ceiling(hp * players * (1m + BarHpPerExtraPlayer * (players - 1)));
    }

    private static T ForRound<T>(IReadOnlyList<T> values, int round) => values[Math.Clamp(round, 0, values.Count - 1)];

    // ── Moves ────────────────────────────────────────────────────────────────

    private const string DecideId = "DECIDE";

    private MoveState _summonBoss = null!;
    private MoveState _buffBoss = null!;
    private MoveState _summonEliteEmpowered = null!;
    private MoveState _emeraldPower = null!;
    private MoveState _powerUp = null!;
    private MoveState _angryAttack = null!;
    private MoveState _finalPowerUp = null!;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        _summonBoss = new MoveState("SUMMON", SummonBossMove, new SummonIntent());
        _buffBoss = new MoveState("BUFF_BOSS", BuffBossMove, new BuffIntent());
        _summonEliteEmpowered = new MoveState("SUMMON_ELITE_EMERALD_POWER", SummonEliteEmpoweredMove, new SummonIntent(), new EmeraldPowerIntent());
        _emeraldPower = new MoveState("EMERALD_POWER", EmeraldPowerOnlyMove, new EmeraldPowerIntent());
        _powerUp = new MoveState("POWER_UP", PowerUpMove, new BuffIntent());
        _angryAttack = new MoveState("ANGRY_ATTACK", AngryAttackMove, new ArchitectAttackIntent(() => AngryHitDamage, () => AngryHits));
        _finalPowerUp = new MoveState("FINAL_POWER_UP", FinalPowerUpMove, new BuffIntent());

        var decide = new ConditionalBranchState(DecideId);
        List<MonsterState> states = [_summonBoss, _buffBoss, _summonEliteEmpowered, _emeraldPower, _powerUp, _angryAttack, _finalPowerUp, decide];
        foreach (var move in states.OfType<MoveState>())
        {
            var captured = move;
            decide.AddState(move, () => Decide() == captured);
            move.FollowUpState = decide;
        }

        return new MonsterMoveStateMachine(states, _summonBoss);
    }

    private MoveState Decide() => Phase switch
    {
        FightPhase.NeedBoss => Round < BossCycle.Count ? _summonBoss : _angryAttack,
        FightPhase.Summons => _summonTurns % 2 == 0 ? _buffBoss
            : CanSummonElite ? _summonEliteEmpowered
            : BossCarriesEmerald ? _emeraldPower
            : _buffBoss,
        FightPhase.PowerUp => _powerUp,
        FightPhase.FinalPowerUp => _finalPowerUp,
        _ => _angryAttack,
    };

    private bool BossCarriesEmerald => _bossColors?.Any(Seized.Contains) ?? false;

    private bool CanSummonElite => GroupsAlive < MaxGroupsAlive && EliteChoices(_bossSlot).Any();

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        StrifeLayout.Reset();
        StrifeScores.CurrentRunDamage = 0;
        StrifeScores.MarkFaced();
        StrifeFightRecord.Reset();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<ArchitectsDesign>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<AncientsPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<FieldExperiment>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<Futile>(context, Creature, 1m, Creature, null);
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
            StrifeFightRecord.NoteHp(player.Creature);
            await Rings.Gain(new ThrowingPlayerChoiceContext(), player.Creature, StartingRings);
        }
        // His first Ring bar is there from the start
        SetBar(ScaledBar(RingBars[0]));
        // Visual only: the players' emeralds circle around them until he takes them
        FightStarted?.Invoke(this);
    }

    // What Cosmo comments on in the ending (cosmetic, see StrifeFightRecord)
    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target.Player is { } player && result.UnblockedDamage > 0 && props.IsPoweredAttack()) StrifeFightRecord.NoteAttackDamage(player);
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        StrifeFightRecord.NoteHp(creature);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Start of the first player turn (after the fight-start passives): he takes every emerald, with a random line. The
    /// ones on his staff put their challenges on.
    /// </summary>
    public override async Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (HasTakenEmeralds || side != CombatSide.Player || Creature.IsDead) return;
        HasTakenEmeralds = true;

        var line = RunRng.MonsterAi.NextInt(YoinkLineCount);
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.YOINK_LINE.{line}"), Creature, VfxColor.DarkGray, VfxDuration.Long);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);

        await ApplyStaffChallenges();

        Relics.ChaosEmeraldRelic.RefreshAll(combatState.Players);
        // Visual only: the emeralds fly from the players to him (orbit and staff), the Emerald wheel button flashes
        EmeraldsTaken?.Invoke(this);
        EmeraldWheelButtonFlash.Request();
    }

    /// <summary>The emeralds on his staff: their challenges are on him / the players (Red: Ritual on him), with the Emerald Bearer marker.</summary>
    private async Task ApplyStaffChallenges()
    {
        var colors = StaffEmeralds;
        if (colors.Count == 0) return;
        var context = new ThrowingPlayerChoiceContext();
        var marker = (EmeraldBearer)ModelDb.Power<EmeraldBearer>().ToMutable();
        marker.SetColors([.. colors], onArchitect: true);
        await PowerCmd.Apply(context, marker, Creature, colors.Count, Creature, null);
        foreach (var color in colors)
        {
            if (color == ChaosEmeraldColor.Red)
            {
                // Red challenge visuals (aura, 💢), visual marker only
                Visuals.EmeraldChallengeVfx.MarkRed(Creature);
                await PowerCmd.Apply<RitualPower>(context, Creature, 1m, Creature, null);
            }
            else if (CombatState.Players.FirstOrDefault() is { } source)
            {
                await ChaosEmeraldHelper.ApplyChallenge(color, CombatState, source, context);
            }
        }
    }

    // ── Summons ──────────────────────────────────────────────────────────────

    private async Task SummonBossMove(IReadOnlyList<Creature> _)
    {
        if (Phase != FightPhase.NeedBoss || Round >= BossCycle.Count) return;
        var round = Round;
        _bossSlot = BossCycle[round];

        // A clean slate for each boss
        var debuffs = Creature.Powers.Where(p => p.Type == PowerType.Debuff).ToList();
        foreach (var debuff in debuffs) await PowerCmd.Remove(debuff);

        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (!CombatState.IsLiveCombat()) return;

        var colors = TakeColors(ForRound(EmeraldsPerBoss, round));
        MainFile.Logger.Info($"[Strife] Round {round}: boss carries {string.Join(", ", colors)} (seized: {string.Join(", ", Seized)})"); //todo : remove debug log

        // Stands back: the elites he summons next step in front of it. Its creatures get Perfected Design (ArchitectsDesign)
        List<Creature> group;
        SummoningBoss = true;
        try { group = await SummonEncounter(PickUnfoughtBoss(_bossSlot), 0, 2); }
        finally { SummoningBoss = false; }
        Phase = FightPhase.Summons;
        _summonTurns = 0;
        _roundStrengthGiven = false;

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
        }
        EmeraldsChanged?.Invoke(this);
    }

    /// <summary>The next emeralds of the shuffled order the players still miss (the first boss always gets <see cref="StrifeConfig.FirstBossEmerald"/>).</summary>
    private List<ChaosEmeraldColor> TakeColors(int count)
    {
        if (_colorOrder == null)
        {
            _colorOrder = Shuffled(ChaosEmeraldHelper.AllColors.Where(c => c != ArchitectEmerald && c != FirstBossEmerald));
            if (FirstBossEmerald != ArchitectEmerald) _colorOrder.Insert(0, FirstBossEmerald);
        }
        var taken = new HashSet<ChaosEmeraldColor>(_staff.Concat(_bossColors ?? []));
        var colors = new List<ChaosEmeraldColor>();
        while (colors.Count < count && _nextColor < _colorOrder.Count)
        {
            var color = _colorOrder[_nextColor++];
            if (Seized.Contains(color) && !taken.Contains(color)) colors.Add(color);
        }
        // Safety net: any other emerald the players still miss
        foreach (var color in ChaosEmeraldHelper.AllColors)
        {
            if (colors.Count >= count) break;
            if (Seized.Contains(color) && !taken.Contains(color) && !colors.Contains(color)) colors.Add(color);
        }
        return colors;
    }

    /// <summary>His boss buff turn: every main enemy of the boss's encounter gains Strength.</summary>
    private async Task BuffBossMove(IReadOnlyList<Creature> _)
    {
        _summonTurns++;
        if (Phase != FightPhase.Summons || _bossGroup == null) return;
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.3f);
        var context = new ThrowingPlayerChoiceContext();
        foreach (var boss in _bossGroup.Where(c => c.IsAlive && IsMainSummon(c)).ToList())
        {
            await PowerCmd.Apply<StrengthPower>(context, boss, BossStrengthBuff, Creature, null);
        }
    }

    private async Task SummonEliteEmpoweredMove(IReadOnlyList<Creature> targets)
    {
        _summonTurns++;
        await EmeraldPowerMove();
        if (Phase != FightPhase.Summons || GroupsAlive >= MaxGroupsAlive) return;
        await SummonEliteMove();
    }

    private async Task EmeraldPowerOnlyMove(IReadOnlyList<Creature> _)
    {
        _summonTurns++;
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

    /// <summary>An elite of the current boss's act (one not summoned yet this fight if possible).</summary>
    private async Task SummonEliteMove()
    {
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        if (!CombatState.IsLiveCombat()) return;
        var choices = EliteChoices(_bossSlot).ToList();
        if (choices.Count == 0) return;
        _summonedElites ??= [];
        var fresh = choices.Where(e => !_summonedElites.Contains(e.Id)).ToList();
        var encounter = RunRng.MonsterAi.NextItem(fresh.Count > 0 ? fresh : choices)!;
        _summonedElites.Add(encounter.Id);
        await SummonEncounter(encounter, 1, 2);
    }

    /// <summary>The elites of that boss slot's act (the act the party went through when there is one).</summary>
    private IEnumerable<EncounterModel> EliteChoices(BossSlot slot)
    {
        IEnumerable<ActModel> acts;
        var runState = CombatState.RunState;
        switch (slot)
        {
            case BossSlot.VisitedAct1:
            case BossSlot.OtherAct1:
            {
                var visitedId = runState.Acts.Count > 0 ? runState.Acts[0].Id : null;
                var visited = Act1Variants.FirstOrDefault(a => a.Id == visitedId) ?? Act1Variants[0];
                acts = slot == BossSlot.VisitedAct1 ? [visited] : Act1Variants.Where(a => a.Id != visited.Id);
                break;
            }
            default:
            {
                var actIndex = slot == BossSlot.Act2 ? 1 : 2;
                acts = actIndex < runState.Acts.Count ? [runState.Acts[actIndex]] : ActsOfIndex(actIndex);
                break;
            }
        }
        return acts.SelectMany(a => a.AllEliteEncounters).Where(CanBeSummoned).DistinctBy(e => e.Id);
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
        // His shockwave and the end of the summon phase kill them all themselves
        if (Phase is FightPhase.Shockwave or FightPhase.PowerUp) return;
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

        // One at a time: each death comes back here and may end the summon phase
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

    /// <summary>His staff emeralds go back to the players (their challenges and the marker on him end).</summary>
    private async Task GiveBackStaffEmeralds()
    {
        var colors = StaffEmeralds.ToList();
        if (Creature.GetPower<EmeraldBearer>() is { } marker) await PowerCmd.Remove(marker);
        _staff = [];
        foreach (var color in colors) await GiveEmeraldBack(color, Creature);
    }

    /// <summary>Growing Impatience strikes: one of his impatient lines (real game path, so the shared RNG is fine).</summary>
    public void SayImpatienceLine() => Say("IMPATIENCE_LINE", ImpatienceLineCount);

    private void Say(string key, int count) =>
        TalkCmd.Play(new LocString("monsters", $"{LocPrefix}.{key}.{RunRng.MonsterAi.NextInt(count)}"), Creature,
            VfxColor.DarkGray, VfxDuration.Long);

    /// <summary>The finale: one of his reactions while the Finish This cards spin (real game path).</summary>
    public void SayFinaleReaction() => Say("FINALE_REACTION", FinaleReactionCount);

    // ── Ring bar ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Shows a Ring bar of that size. His real HP stays infinite (damage numbers and on-hit effects see the full hit);
    /// the health bar draws <see cref="BarHp"/> / <see cref="BarMax"/> instead (<see cref="ArchitectDamageBarPatch"/>).
    /// </summary>
    private void SetBar(int rings)
    {
        BarMax = rings;
        BarHp = rings;
        Creature.HpDisplay = HpDisplay.Normal;
        Creature.SetMaxHpInternal(InfiniteHp);
        Creature.SetCurrentHpInternal(InfiniteHp);
        DamageChanged?.Invoke(this);
    }

    private void HideBar()
    {
        BarMax = 0;
        BarHp = 0;
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
        Creature.SetMaxHpInternal(InfiniteHp);
        Creature.SetCurrentHpInternal(InfiniteHp);
        DamageChanged?.Invoke(this);
    }

    /// <summary>Rings stolen off his bar (real damage / debuffs only, see <see cref="ArchitectsDesign"/>).</summary>
    public async Task OnBarDamaged(int stolen)
    {
        // His real HP is infinite behind the scenes
        if (Creature.IsAlive && Creature.CurrentHp < Creature.MaxHp) Creature.SetCurrentHpInternal(Creature.MaxHp);
        if (!ShowsBar || stolen <= 0 || Phase == FightPhase.Shockwave) return;

        BarHp = Math.Max(0, BarHp - stolen);
        DamageChanged?.Invoke(this);
        if (BarHp > 0) return;
        await Shockwave();
    }

    /// <summary>
    /// A Ring bar emptied (right away, like the Terror Eel's second phase): his staff emeralds go back, every player loses
    /// all their Rings, his summons die (a boss still alive gives him its round's Strength). Then the next round (new staff
    /// emeralds, a bigger bar, the next boss), or after the 3rd bar the Finish This phase.
    /// </summary>
    private async Task Shockwave()
    {
        if (Phase == FightPhase.Shockwave) return;
        Phase = FightPhase.Shockwave;
        Creature.GetPower<MakeYourPoint>()?.Trigger();
        HideBar();

        Say("EMERALD_LOST_LINE", EmeraldLostLineCount);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.2f);
        // Visual only
        StrifeShockwaveVfx.Play(Creature);

        await GiveBackStaffEmeralds();

        foreach (var player in CombatState.Players)
        {
            if (player.Creature.GetPower<Rings>() is not { } rings) continue;
            RingScatter.Play(player.Creature, rings.Amount);
            await PowerCmd.Remove(rings);
        }

        var bossAlive = _bossGroup != null && _bossGroup.Any(c => IsMainSummon(c) && IsStillFighting(c));
        await EliminateSummons();
        // The boss died in the shockwave: its emerald goes back, and its Strength goes to him right away
        await GiveBackBossEmeralds();
        if (bossAlive) await GainRoundStrength();
        _groups?.Clear();
        _bossGroup = null;
        StrifeLayout.ArrangeDeferred();

        Round++;
        AngryHits = AngryStartingHits;
        if (Round < RingBars.Count && Round < BossCycle.Count)
        {
            _staff = TakeColors(ForRound(StaffEmeraldsPerRound, Round));
            await ApplyStaffChallenges();
            EmeraldsChanged?.Invoke(this);
            SetBar(ScaledBar(RingBars[Round]));
            Phase = FightPhase.NeedBoss;
            SetMoveImmediate(_summonBoss);
            return;
        }

        // The last bar: every emerald is back, and the players can finish him
        foreach (var color in Seized.ToList()) await GiveEmeraldBack(color, Creature);
        Phase = FightPhase.FinalPowerUp;
        SetMoveImmediate(_finalPowerUp);
        var context = new ThrowingPlayerChoiceContext();
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive))
        {
            await PowerCmd.Apply<StrifeTodo1>(context, player.Creature, 1m, Creature, null);
        }
        StrifeFinalePreload.Start(CombatState.Players);
        StrifeMusic.Refresh();
    }

    /// <summary>
    /// Kills a summon for good: without the powers that bring it back (Test Subject) or let it do something after its death
    /// (Waterfall Giant's explosion), even if it's already "dead" and waiting to come back.
    /// </summary>
    private static async Task Eliminate(Creature summon)
    {
        foreach (var power in summon.Powers.Where(p => p is AdaptablePower or SteamEruptionPower).ToList())
        {
            await PowerCmd.Remove(power);
        }
        await CreatureCmd.Kill(summon, force: true);
    }

    /// <summary>Kills everything he summoned that's still in the fight.</summary>
    private async Task EliminateSummons()
    {
        foreach (var summon in CombatState.GetTeammatesOf(Creature).Where(c => c != Creature).ToList())
        {
            if (CombatState.Enemies.Contains(summon) && IsStillFighting(summon)) await Eliminate(summon);
        }
    }

    /// <summary>
    /// The boss is beaten: the elites still there die with it (since 2026-12-20), its emerald goes back, and he powers up on
    /// his next move. Never right away, even if it died during
    /// the enemy turn (Waterfall Giant's explosion): his attack is always shown one turn ahead.
    /// </summary>
    private async Task EndSummonPhase()
    {
        if (Phase != FightPhase.Summons) return;
        // First: each of the deaths below comes back to OnSummonDied
        Phase = FightPhase.PowerUp;

        await EliminateSummons();
        await GiveBackBossEmeralds();
        _groups?.Clear();
        _bossGroup = null;

        Say("BOSS_BEATEN_LINE", BossBeatenLineCount);
        StrifeLayout.ArrangeDeferred();
        SetMoveImmediate(_powerUp);
    }

    /// <summary>He's very angry: the round's Strength, and attacks from his next turn on.</summary>
    private async Task PowerUpMove(IReadOnlyList<Creature> _)
    {
        if (Phase != FightPhase.PowerUp) return;
        Say("POWER_UP_LINE", PowerUpLineCount);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        await GainRoundStrength();
        StartAngry();
    }

    private void StartAngry()
    {
        Phase = FightPhase.Angry;
        AngryHits = AngryStartingHits;
        Creature.GetPower<MakeYourPoint>()?.Trigger();
    }

    private async Task GainRoundStrength()
    {
        if (_roundStrengthGiven) return;
        _roundStrengthGiven = true;
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, ForRound(AngryStrength, Round), Creature, null);
    }

    /// <summary>His 3rd bar is gone: so angry he gains <see cref="StrifeConfig.FinalStrength"/> and attacks forever.</summary>
    private async Task FinalPowerUpMove(IReadOnlyList<Creature> _)
    {
        if (Phase != FightPhase.FinalPowerUp) return;
        Say("POWER_UP_LINE", PowerUpLineCount);
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.3f);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, FinalStrength, Creature, null);
        Phase = FightPhase.Final;
        AngryHits = AngryStartingHits;
    }

    /// <summary>Instakills (Doom, executes) count as the rest of his bar's worth of damage.</summary>
    public async Task OnInstakilled()
    {
        if (!ShowsBar) return;
        var remaining = Math.Max(1, BarHp);
        AddDamage(remaining);
        await OnBarDamaged(RingsStolenBy(remaining));
    }

    // ── Attacks ──────────────────────────────────────────────────────────────

    private async Task AngryAttackMove(IReadOnlyList<Creature> _)
    {
        if (Phase is not (FightPhase.Angry or FightPhase.Final or FightPhase.NeedBoss)) return;
        var hits = AngryHits;
        AngryHits += AngryExtraHitsPerTurn;
        await DamageCmd.Attack(AngryHitDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(null);
    }

    /// <summary>
    /// The end of the finale (<see cref="StrifeFinale"/>): he "dies" (in-story he survives), the defeat is recorded and the
    /// fight is won. Music stays off for the rest of the run.
    /// </summary>
    public async Task DefeatByFinale()
    {
        if (Design is { AllowDeath: true } || Creature.IsDead) return;
        StrifeMusic.Silenced = true;
        StrifeMusic.Refresh();
        StrifeScores.MarkDefeated(StrifeRun.State);
        StrifeFightRecord.Complete(CombatState.Players);
        if (Design is { } design) design.AllowDeath = true;
        foreach (var summon in CombatState.GetTeammatesOf(Creature).Where(c => c != Creature && c.IsAlive).ToList())
        {
            await CreatureCmd.Kill(summon, force: true);
        }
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

    public override string? CustomRunHistoryIconPath => Path.Join(MainFile.ResPath, "images", "map", "strife_architect_boss.png");
    public override string? CustomRunHistoryIconOutlinePath => Path.Join(MainFile.ResPath, "images", "map", "strife_architect_boss_outline.png");

    // Rewards stay on: the rewards screen (empty after the last act's boss) is where "Proceed" leads to the ending
}
