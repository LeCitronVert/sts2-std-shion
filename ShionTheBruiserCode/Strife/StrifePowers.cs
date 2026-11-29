using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Hidden power on the Act 4 Architect. Like Obscura and Parafright, his buffs are shared with ALL the enemies he summons:
/// his Strength / Vigor buffs go on him and every living summon (<see cref="StrifeArchitect"/>'s buff move), and a summon
/// that joins later gets the Strength his buffs gave him and his current Vigor. Debuffs on him are never shared. Also:
/// <list type="bullet">
/// <item>He can't die until he's "defeated", and a hit never takes him below 1 HP. His HP is his current health bar
/// (summon phase or DPS check, see <see cref="StrifeArchitect"/>), infinite behind the scenes between phases.
/// The damage he takes is also added up (<see cref="StrifeArchitect.TotalDamage"/>).</item>
/// <item>Whoever damages him gains that many Rings: the player, or the owner of the pet / Osty that hit him.</item>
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

        // Only what his own buffs gave him: debuffs on him (Make Your Point, players' Strength down...) aren't shared
        var strength = Architect?.SharedStrength ?? 0;
        if (strength > 0) await PowerCmd.Apply<StrengthPower>(context, creature, strength, Owner, null);
        var vigor = Owner.GetPowerAmount<VigorPower>();
        if (vigor > 0) await PowerCmd.Apply<VigorPower>(context, creature, vigor, Owner, null);
    }

    /// <summary>Damage of the current hit before it was capped (see <see cref="ModifyHpLostAfterOstyLate"/>).</summary>
    private decimal _uncappedHpLoss;

    // Only called by real damage. The hit never takes him below 1 HP: at 0 his node plays its death and is removed,
    // even though the death itself is prevented. The full amount still counts (score, Field Experiment, Make Your Point).
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || AllowDeath || amount <= 0) return amount;
        _uncappedHpLoss += amount;
        return Math.Min(amount, Math.Max(0, Owner.CurrentHp - 1));
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || AllowDeath) return;

        var unblocked = (int)Math.Max(result.UnblockedDamage, _uncappedHpLoss);
        _uncappedHpLoss = 0;
        var total = result.BlockedDamage + unblocked;
        Architect?.AddDamage(total);

        // The attacker gains Rings equal to the damage he suffered
        if (unblocked > 0 && (dealer?.Player ?? dealer?.PetOwner) is { } attacker && attacker.Creature.IsAlive)
        {
            await Rings.Gain(choiceContext, attacker.Creature, unblocked);
        }

        if (Architect is { } architect) await architect.OnBarDamaged(unblocked);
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
/// While anything he summoned is still fighting, the Architect takes only <see cref="StrifeConfig.DamageTakenWhileSummons"/>
/// of the damage (so the Rings it gives drop too). Since 2026-11-28 he can always be targeted.
/// </summary>
public sealed class FieldExperiment : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Percent", StrifeConfig.DamageTakenWhileSummons * 100m)];

    private bool Protects(Creature? creature) =>
        creature == Owner && Owner.IsAlive && Owner.Monster is StrifeArchitect { AnySummonAlive: true };

    /// <summary>Whether this creature is an Architect currently protected by his Field Experiment.</summary>
    public static bool IsProtected(Creature creature) => creature.GetPower<FieldExperiment>()?.Protects(creature) ?? false;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
        , CardPlay? cardPlay
    ) =>
        Protects(target) ? StrifeConfig.DamageTakenWhileSummons : 1m;
}

/// <summary>
/// DPS check. When his summon-phase health bar is emptied, his summons vanish and he's stunned; his bar comes back and he
/// attacks every turn (50% more each consecutive turn) until it's emptied again. Then he summons his next boss. Each of his attacks makes the next checks deal 20% more damage, with one
/// more hit, and gives them 20% more health. Information only: the logic is in <see cref="StrifeArchitect"/>.
/// </summary>
public sealed class MakeYourPoint : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>Visual only: when a check starts or is broken.</summary>
    public void Trigger() => Flash();
}

/// <summary>
/// Since 2026-11-28: every (Limit) cards a player plays in a turn, every enemy gains
/// <see cref="StrifeConfig.ImpatienceStrength"/> Strength and <see cref="StrifeConfig.ImpatienceVigor"/> Vigor. The
/// <see cref="StrifeConfig.ImpatienceProcsToEndTurn"/>th time in a turn, that player's turn ends and they can't play any more.
/// Each player is counted separately; a card replayed several times in a row counts once.
/// Its number is the Limit; the Architect lowers it during his buff cycle.
/// </summary>
public sealed class GrowingImpatience : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Strength", StrifeConfig.ImpatienceStrength),
        new DynamicVar("Vigor", StrifeConfig.ImpatienceVigor),
        new DynamicVar("Procs", StrifeConfig.ImpatienceProcsToEndTurn),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<VigorPower>()];

    // Created on first use: a field initializer would be shared with the canonical model by MutableClone
    private Dictionary<Player, int>? _playedThisTurn;
    private Dictionary<Player, int>? _procsThisTurn;

    private int Played(Player player) => _playedThisTurn?.GetValueOrDefault(player) ?? 0;

    public int Procs(Player player) => _procsThisTurn?.GetValueOrDefault(player) ?? 0;

    private bool IsDone(Player player) => Procs(player) >= StrifeConfig.ImpatienceProcsToEndTurn;

    /// <summary>Cards that player can still play this turn before the next proc (for the indicator next to the energy counter).</summary>
    public int CardsLeft(Player player) => IsDone(player) ? 0 : Math.Max(0, Amount - Played(player));

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var player = cardPlay.Card.Owner;
        if (player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        if (Owner.CombatState is not { CurrentSide: CombatSide.Player } combatState) return;
        // A card replayed several times in a row counts once
        if (!cardPlay.IsFirstInSeries || IsDone(player)) return;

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

        var enemies = combatState.Enemies.Where(e => e.IsAlive).ToList();
        await PowerCmd.Apply<StrengthPower>(choiceContext, enemies, StrifeConfig.ImpatienceStrength, Owner, null);
        await PowerCmd.Apply<VigorPower>(choiceContext, enemies, StrifeConfig.ImpatienceVigor, Owner, null);

        if (procs < StrifeConfig.ImpatienceProcsToEndTurn) return;
        // Like Void Form: every client ends that player's turn at the same point. In multiplayer that only marks them
        // as done (the turn ends once everyone is), so ShouldPlay also stops them from playing anything else.
        PlayerCmd.EndTurn(player, false);
    }

    /// <summary>Once a player's turn was ended by it, they can't play any more this turn (autoplays included).</summary>
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (Owner.CombatState?.CurrentSide != CombatSide.Player || card.Owner is not { } player) return true;
        return !IsDone(player);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _playedThisTurn?.Clear();
            _procsThisTurn?.Clear();
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// On the boss the Architect gave an emerald to: beat it (and the rest of its encounter) to win that emerald back. Its
/// emerald's Special Stage challenge is on while it fights. The icon is its emerald.
/// </summary>
public sealed class EmeraldBearer : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar("Emerald")];

    private ChaosEmeraldColor _color = ChaosEmeraldColor.Grey;

    private string EmeraldImage => $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(_color)}.png".RelicImagePath();

    public override string CustomPackedIconPath => EmeraldImage;
    public override string CustomBigIconPath => EmeraldImage;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromRelic(ChaosEmeraldHelper.SoloRelic(_color));

    public void SetColor(ChaosEmeraldColor color)
    {
        AssertMutable();
        _color = color;
        ((StringVar)DynamicVars["Emerald"]).StringValue = ChaosEmeraldHelper.SoloRelic(color).Title.GetFormattedText();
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
