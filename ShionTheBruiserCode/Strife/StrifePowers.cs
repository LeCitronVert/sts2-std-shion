using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Hidden power on the Act 4 Architect (since 2026-12-01 his Strength is no longer shared with his summons):
/// <list type="bullet">
/// <item>He can't die until he's "defeated", and a hit never takes him below 1 HP. His HP is his current health bar
/// (summon phase or DPS check, see <see cref="StrifeArchitect"/>), infinite behind the scenes between phases.
/// The damage he takes is also added up (<see cref="StrifeArchitect.TotalDamage"/>).</item>
/// <item>Whoever damages him gains that many Rings: the player, or the owner of the pet / Osty that hit him (relics,
/// powers and other indirect damage included, as long as it names a dealer). Damage with no dealer, such as Poison or
/// Confusion ticking, gives none. Instead (since 2026-12-03), a player who inflicts a debuff on him gains Rings equal
/// to the amount inflicted (see <see cref="AfterPowerAmountChanged"/>).</item>
/// <item>Doom that empties a check's health bar is used up; Doom that didn't trigger stays on him between phases.</item>
/// </list>
/// His summons have no Ring Bounty. Each one gets Minion when it joins (Minions don't count as kills for Fatal effects
/// such as Feed or Hand of Greed); the creatures of a boss encounter he summons also get <see cref="PerfectedDesign"/>
/// (not his elites, nor what those bosses summon later).
/// </summary>
public sealed class ArchitectsDesign : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override bool IsVisibleInternal => false;

    /// <summary>Set by the Architect only when he's "defeated".</summary>
    public bool AllowDeath { get; set; }

    private StrifeArchitect? Architect => Owner.Monster as StrifeArchitect;

    public override bool ShouldDie(Creature creature) => creature != Owner || AllowDeath;

    public override async Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (creature == Owner || creature.Side != Owner.Side || creature.Monster == null || Owner.IsDead) return;
        var context = new ThrowingPlayerChoiceContext();

        if (Architect is { SummoningBoss: true })
        {
            await PowerCmd.Apply<PerfectedDesign>(context, creature, 1m, Owner, null);
            var extraHp = creature.MaxHp * (StrifeConfig.PerfectedDesignHpMultiplier - 1m);
            if (extraHp > 0) await CreatureCmd.GainMaxHp(creature, extraHp);
        }
        if (!creature.HasPower<MinionPower>()) await PowerCmd.Apply<MinionPower>(context, creature, 1m, Owner, null);

    }

    /// <summary>The part of the current hit that was capped off (see <see cref="ModifyHpLostAfterOstyLate"/>).</summary>
    private decimal _overflow;

    // The hit never takes him below 1 HP: at 0 his node plays its death and is removed,
    // even though the death itself is prevented. The full amount still counts (score, Field Experiment, Make Your Point).
#if STS2_BETA
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner || AllowDeath) return amount;
        var capped = Math.Min(amount, Math.Max(0, Owner.CurrentHp - 1));
        // Assigned, never added up: on beta, a real hit runs this twice (its damage used to count double for the Rings).
        // Damage previews (beta) run it too: they don't touch it.
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        if (!preview) _overflow = Math.Max(0m, amount - capped);
        return amount <= 0 ? amount : capped;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || AllowDeath) return;

        var unblocked = result.UnblockedDamage + (int)_overflow;
        _overflow = 0;
        var total = result.BlockedDamage + unblocked;
        Architect?.AddDamage(total);
        if (Architect is not { } architect) return;

        // Since 2026-12-08 the full damage counts (score, numbers, on-hit effects), but his Ring bar only loses the
        // Rings stolen: the damage itself while he intends to attack, its number of digits otherwise (Ancient's Power).
        var stolen = architect.RingsStolenBy(unblocked);
        if (stolen > 0 && (dealer?.Player ?? dealer?.PetOwner) is { } attacker && attacker.Creature.IsAlive)
        {
            await Rings.Gain(choiceContext, attacker.Creature, stolen);
        }
        await architect.OnBarDamaged(stolen);
    }

    /// <summary>
    /// A player (or their pet / Osty) who inflicts a debuff on him gains Rings equal to the amount inflicted. Debuffs
    /// that go negative (like Strength below 0) count the amount taken off. Ticking down and removal give nothing
    /// (no applier, or the wrong direction). Since 2026-12-05 he plays the <see cref="RingScatter"/> for the Rings granted.
    /// </summary>
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power.Owner != Owner || AllowDeath || Owner.IsDead || power.Type != PowerType.Debuff) return;
        if ((applier?.Player ?? applier?.PetOwner) is not { } player || !player.Creature.IsAlive) return;

        var inflicted = (int)(power.Amount < 0 ? -amount : amount);
        if (inflicted <= 0 || Architect is not { } architect) return;
        // Since 2026-12-08 inflicting a debuff steals Rings off his bar too (its digits while he doesn't intend to attack)
        var stolen = architect.RingsStolenBy(inflicted);
        if (stolen <= 0) return;
        // Visual only: the Rings burst out of him, as many as are granted
        RingScatter.Play(Owner, stolen);
        await Rings.Gain(choiceContext, player.Creature, stolen);
        await architect.OnBarDamaged(stolen);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Owner)
        {
            if (wasRemovalPrevented && !AllowDeath) await RecoverFromInstakill();
            return;
        }
        if (creature.Side == Owner.Side && Owner.IsAlive)
        {
            if (Architect is { } architect) await architect.OnSummonDied();
            // Visual only: he stands back up once his last summon is gone, and the others close the gap
            StrifeLayout.ArrangeDeferred();
        }
    }

    /// <summary>Doom that triggered on him (it emptied a check's health bar) is used up.</summary>
    public override async Task AfterDiedToDoom(PlayerChoiceContext choiceContext, IReadOnlyList<Creature> creatures)
    {
        if (!creatures.Contains(Owner) || AllowDeath || Owner.GetPower<DoomPower>() is not { } doom) return;
        await PowerCmd.Remove(doom);
    }

    /// <summary>
    /// Every instakill (Doom, <see cref="CreatureCmd.Kill(Creature, bool)"/>, <see cref="CreatureCmd.SetCurrentHp"/> to 0,
    /// other mods' executes...) sets his HP to 0 before asking <see cref="ShouldDie"/>. His death is prevented, but he'd stay
    /// at 0 HP: "dead" and stuck. Undo it here (the base game re-kills him if he's still dead after this):
    /// while his health bar is shown, it empties it (what's left of it counts as damage), otherwise his HP goes back to full.
    /// </summary>
    private async Task RecoverFromInstakill()
    {
        if (!Owner.IsDead) return;
        if (Architect is { } architect) await architect.OnInstakilled();
        if (Owner.IsDead) Owner.SetCurrentHpInternal(Owner.MaxHp);
    }
}

/// <summary>
/// On the bosses the Architect summons (not his elites): double HP (given once when it joins, see
/// <see cref="ArchitectsDesign"/>) and double damage dealt (<see cref="StrifeConfig.PerfectedDesignHpMultiplier"/>,
/// <see cref="StrifeConfig.PerfectedDesignDamageDealt"/>). Since 2026-11-29 it no longer reduces the damage it takes.
/// </summary>
public sealed class PerfectedDesign : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    // No icon drawn yet (MISSING_IMAGES.tsv)
    public override string CustomPackedIconPath => "ring_bounty.png".PowerImagePath();
    public override string CustomBigIconPath => "ring_bounty.png".BigPowerImagePath();

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
        , CardPlay? cardPlay
    )
    {
        return dealer == Owner && target != Owner ? StrifeConfig.PerfectedDesignDamageDealt : 1m;
    }
}

/// <summary>
/// Multiplayer only: whenever the Architect himself kills a player (not a pet, Osty or summon), he gains 100 Strength.
/// </summary>
public sealed class BalanceInAllThings : ShionTheBruiserPower
{
    public const int StrengthGain = 100;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthGain", StrengthGain)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (dealer != Owner || !target.IsPlayer || !result.WasTargetKilled || Owner.IsDead) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, StrengthGain, Owner, null);
    }
}

/// <summary>
/// Since 2026-12-08: while anything he summoned is still fighting, attacks that hit a random enemy never pick the Architect
/// (see <see cref="StrifeArchitectMultiTargetPatch"/>). Since 2026-12-12 nothing that picks a random enemy does: Lightning
/// orbs, cards played on a random enemy by powers... (<see cref="StrifeRandomTargetPatch"/>). It no longer reduces the
/// damage he takes, and what hits ALL enemies still hits him.
/// </summary>
public sealed class FieldExperiment : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    private bool Protects(Creature? creature) =>
        creature == Owner && Owner.IsAlive && Owner.Monster is StrifeArchitect { AnySummonAlive: true };

    /// <summary>Whether this creature is an Architect currently left out of random targets by his Field Experiment.</summary>
    public static bool IsProtected(Creature creature) => creature.GetPower<FieldExperiment>()?.Protects(creature) ?? false;

    /// <summary>
    /// The creatures a random effect may pick: without a protected Architect, unless he's the only choice. Every "random
    /// enemy" pick of the mod goes through it; the base game's do through <see cref="StrifeRandomTargetPatch"/>.
    /// </summary>
    public static IEnumerable<Creature> RandomTargets(IEnumerable<Creature> candidates)
    {
        var all = candidates.ToList();
        if (!all.Any(IsProtected)) return all;
        var others = all.Where(c => !IsProtected(c)).ToList();
        return others.Count > 0 ? others : all;
    }
}

/// <summary>
/// The Architect's multihit resistance (since 2026-12-12): each hit of an attack on him deals <see cref="StrifeConfig.MultihitResistancePerHit"/>
/// less than the previous one (100%, 90%, 80%...), and an attack can't hit him more than
/// <see cref="StrifeConfig.MaxHitsPerAttack"/> times (its further hits skip him, see
/// <see cref="StrifeArchitectMultiTargetPatch"/>). An attack = everything one play of a card does, even in several commands.
/// </summary>
public sealed class Futile : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    // No icon of its own yet (MISSING_IMAGES.tsv): the Ring icon
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Resistance", StrifeConfig.MultihitResistancePerHit * 100m),
        new DynamicVar("MaxHits", StrifeConfig.MaxHitsPerAttack),
    ];

    private sealed class HitCounter
    {
        public int Hits;
    }

    // Created on first use: a field initializer would be shared with the canonical model by MutableClone
    /// <summary>The attacks going on, innermost last (an attack can set off another one).</summary>
    private List<(AttackCommand Command, HitCounter Counter)>? _current;
    private Dictionary<CardPlay, HitCounter>? _byPlay;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker == null || command.Attacker.Side == Owner.Side) return Task.CompletedTask;
        HitCounter? counter = null;
        if (command.CardPlay is { } play)
        {
            _byPlay ??= new Dictionary<CardPlay, HitCounter>(ReferenceEqualityComparer.Instance);
            if (!_byPlay.TryGetValue(play, out counter)) _byPlay[play] = counter = new HitCounter();
        }
        _current ??= [];
        _current.Add((command, counter ?? new HitCounter()));
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        _current?.RemoveAll(a => a.Command == command);
        return Task.CompletedTask;
    }

    /// <summary>The counter of the attack this damage belongs to, if it's a hit of one.</summary>
    private HitCounter? CounterOf(Creature? dealer, CardModel? cardSource, ValueProp props)
    {
        if (_current is not { Count: > 0 }) return null;
        var (command, counter) = _current[^1];
        return dealer == command.Attacker && cardSource == command.ModelSource as CardModel && props.HasFlag(ValueProp.Move)
            ? counter
            : null;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
        , CardPlay? cardPlay
    )
    {
        if (target != Owner || CounterOf(dealer, cardSource, props) is not { } counter) return 1m;
        return Math.Max(0m, 1m - StrifeConfig.MultihitResistancePerHit * counter.Hits);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && CounterOf(dealer, cardSource, props) is { } counter) counter.Hits++;
        return Task.CompletedTask;
    }

    /// <summary>Whether this attack already hit that creature (an Architect) as many times as it can.</summary>
    public static bool IsMaxedOut(Creature creature, AttackCommand command) =>
        creature.GetPower<Futile>()?._current?.FirstOrDefault(a => a.Command == command).Counter
            is { Hits: >= StrifeConfig.MaxHitsPerAttack };

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        _byPlay?.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Ancient's Power (since 2026-12-08): while the Architect doesn't intend to attack, the damage he takes (and debuff stacks
/// inflicted on him) only steal as many Rings off his bar as the amount has digits (1-9 → 1, 10-99 → 2...). The damage
/// itself is untouched: numbers, score and on-hit effects see all of it. Information only: the logic is in
/// <see cref="StrifeArchitect.RingsStolenBy"/>.
/// </summary>
public sealed class AncientsPower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    // No icon of its own yet (MISSING_IMAGES.tsv): the Ring icon
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;
}

/// <summary>
/// Angry phase (since 2026-12-08). When the boss he summoned is beaten, he powers up and attacks every turn, one more hit
/// each time. When his Ring bar is emptied, his shockwave blasts away every player's Rings and kills his summons.
/// Information only: the logic is in <see cref="StrifeArchitect"/>.
/// </summary>
public sealed class MakeYourPoint : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>Visual only: when a check starts or is broken.</summary>
    public void Trigger() => Flash();
}

/// <summary>
/// Since 2026-12-01: every (Limit) cards a player plays in a turn, the Architect attacks that player with lightning (the
/// Act 3 event's kill effect; a real attack since 2026-12-03, with a line each time) for <see cref="StrifeConfig.ImpatienceDamage"/> (40, then 60, then 80 in the same turn). The
/// last time, that player's turn also ends and they can't play any more. Each player is counted separately; a card
/// replayed several times in a row counts once. Its number is the Limit. Since 2026-12-12, the first play of each
/// Interesting card (<see cref="Interesting"/>) each turn doesn't count, and once every emerald is won back the Limit drops
/// by <see cref="StrifeConfig.FinalImpatienceLimitDrop"/> each turn.
/// </summary>
public sealed class GrowingImpatience : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Damage1", StrifeConfig.ImpatienceDamage[0]),
        new DynamicVar("Damage2", StrifeConfig.ImpatienceDamage[1]),
        new DynamicVar("Damage3", StrifeConfig.ImpatienceDamage[2]),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DreamersKeywords.Interesting)];

    // Created on first use: a field initializer would be shared with the canonical model by MutableClone
    private Dictionary<Player, int>? _playedThisTurn;
    private Dictionary<Player, int>? _procsThisTurn;
    private HashSet<CardModel>? _interestingThisTurn;

    private int Played(Player player) => _playedThisTurn?.GetValueOrDefault(player) ?? 0;

    public int Procs(Player player) => _procsThisTurn?.GetValueOrDefault(player) ?? 0;

    private bool IsDone(Player player) => Procs(player) >= StrifeConfig.ImpatienceProcsToEndTurn;

    /// <summary>Cards that player can still play this turn before the next proc (for the indicator next to the energy counter).</summary>
    public int CardsLeft(Player player) => IsDone(player) ? 0 : Math.Max(0, Amount - Played(player));

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var player = cardPlay.Card.Owner;
        if (player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.IsDead) return;
        if (Owner.CombatState is not { CurrentSide: CombatSide.Player }) return;
        // A card replayed several times in a row counts once
        if (!cardPlay.IsFirstInSeries || IsDone(player)) return;
        // Interesting: the first time that card is played this turn is free
        if (cardPlay.Card.Keywords.Contains(DreamersKeywords.Interesting)
            && (_interestingThisTurn ??= []).Add(cardPlay.Card)) return;

        _playedThisTurn ??= new Dictionary<Player, int>();
        var played = Played(player) + 1;
        _playedThisTurn[player] = played;
        if (played < Amount) return;

        // One proc: the count starts over
        _playedThisTurn[player] = 0;
        _procsThisTurn ??= new Dictionary<Player, int>();
        var procs = Procs(player) + 1;
        _procsThisTurn[player] = procs;
        Flash();

        await Strike(choiceContext, player.Creature, StrifeConfig.ImpatienceDamage[Math.Min(procs, StrifeConfig.ImpatienceDamage.Count) - 1]);

        if (procs < StrifeConfig.ImpatienceProcsToEndTurn || player.Creature.IsDead) return;
        // Like Void Form: every client ends that player's turn at the same point. In multiplayer that only marks them
        // as done (the turn ends once everyone is), so ShouldPlay also stops them from playing anything else.
        PlayerCmd.EndTurn(player, false);
    }

    /// <summary>
    /// The damage the next strike on that player would deal right now, before Block (his Strength, their Vulnerable...).
    /// 0 once their turn is over. Preview only (the clock next to the energy counter).
    /// </summary>
    public int ForecastDamage(Player player)
    {
        if (IsDone(player) || Owner.IsDead || player.Creature.IsDead) return 0;
        var damage = Hook.ModifyDamage(player.RunState, Owner.CombatState, player.Creature, Owner,
            StrifeConfig.ImpatienceDamage[Math.Min(Procs(player), StrifeConfig.ImpatienceDamage.Count - 1)], ValueProp.Move,
            null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
        return Math.Max(0, (int)damage);
    }

    private static readonly AccessTools.FieldRef<AttackCommand, ICombatState?> AttackTargetsAllOpponents =
        AccessTools.FieldRefAccess<AttackCommand, ICombatState?>("_combatState");

    /// <summary>
    /// One of his attacks (since 2026-12-03): a random line, then the Act 3 Architect event's lightning and a fire burst
    /// on that player only. Powered, so his Strength / Weak and their Vulnerable etc. apply.
    /// </summary>
    private async Task Strike(PlayerChoiceContext choiceContext, Creature target, int damage)
    {
        (Owner.Monster as StrifeArchitect)?.SayImpatienceLine();
        var attack = DamageCmd.Attack(damage).FromMonster(Owner.Monster!);
        // FromMonster targets every player; aim it at the one who played too many cards instead
        AttackTargetsAllOpponents(attack) = null;
        await attack.Targeting(target)
            .WithAttackerAnim("Attack", 0.5f)
            .WithHitFx("vfx/vfx_attack_lightning")
            .WithHitVfxNode(t => NFireBurstVfx.Create(t, 1f))
            .Execute(choiceContext);
    }

    /// <summary>Once a player's turn was ended by it, they can't play any more this turn (autoplays included).</summary>
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (Owner.CombatState?.CurrentSide != CombatSide.Player || card.Owner is not { } player) return true;
        return !IsDone(player);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player) return;
        _playedThisTurn?.Clear();
        _procsThisTurn?.Clear();
        _interestingThisTurn?.Clear();

        // Final stretch: less and less patience
        if (Owner.IsDead || Owner.Monster is not StrifeArchitect { InFinishPhase: true }) return;
        var drop = Math.Min(StrifeConfig.FinalImpatienceLimitDrop, Amount - StrifeConfig.MinImpatienceLimit);
        if (drop > 0) await PowerCmd.ModifyAmount(choiceContext, this, -drop, null, null);
    }
}

/// <summary>
/// On the boss the Architect gave emeralds to (or on him, for the one on his staff): beat it (and the rest of its
/// encounter) to win them back. Their Emerald Challenges are on while it fights. The icon is its first emerald.
/// </summary>
public sealed class EmeraldBearer : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    /// <summary>Amount = how many emeralds it carries (shown on the icon).</summary>
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new StringVar("Emerald"), new DynamicVar("Count", 1), new DynamicVar("OnArchitect", 0)];

    private List<ChaosEmeraldColor> _colors = [ChaosEmeraldColor.Grey];

    public IReadOnlyList<ChaosEmeraldColor> Colors => _colors;

    private string EmeraldImage => $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(_colors[0])}.png".RelicImagePath();

    public override string CustomPackedIconPath => EmeraldImage;
    public override string CustomBigIconPath => EmeraldImage;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        _colors.SelectMany(SpecialStage.ChallengeHoverTips);

    public void SetColors(IReadOnlyList<ChaosEmeraldColor> colors, bool onArchitect)
    {
        AssertMutable();
        if (colors.Count == 0) return;
        _colors = [.. colors];
        var names = _colors.Select(c => ChaosEmeraldHelper.SoloRelic(c).Title.GetFormattedText()).ToList();
        ((StringVar)DynamicVars["Emerald"]).StringValue = names.Count == 1
            ? names[0]
            : string.Join(", ", names.Take(names.Count - 1)) + " & " + names[^1];
        DynamicVars["Count"].BaseValue = names.Count;
        DynamicVars["OnArchitect"].BaseValue = onArchitect ? 1 : 0;
        InvokeDisplayAmountChanged();
    }
}

/// <summary>
/// When this enemy dies, every player gains this many Rings. At the end of each of its turns, it drops by the
/// number of turns it has been alive (1, then 2, then 3...).
/// </summary>
public sealed class RingBounty : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => "ring_bounty.png".PowerImagePath();
    public override string CustomBigIconPath => "ring_bounty.png".BigPowerImagePath();

    private int _turnsAlive;

    public override async Task BeforeDeath(Creature creature)
    {
        if (creature != Owner || Amount <= 0 || Owner.CombatState is not { } combatState) return;
        Flash();
        foreach (var player in combatState.Players)
        {
            await Rings.Gain(new ThrowingPlayerChoiceContext(), player.Creature, Amount);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.IsDead) return;
        _turnsAlive++;
        await PowerCmd.ModifyAmount(choiceContext, this, -Math.Min(Amount, _turnsAlive), null, null, silent: true);
    }
}
