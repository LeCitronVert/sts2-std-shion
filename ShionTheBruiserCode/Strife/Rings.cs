using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Rings: a buff of their own (not the player's Gold). Unblocked attack damage you take is reduced by your Ring count, and
/// so is all damage from Emerald Challenges (Cyan, Grey: <see cref="ChallengeDamage"/>), Unblockable or not. Other damage
/// (HP loss, powers, your own) isn't affected. Each point absorbed spends 1 Ring (since 2026-12-20), so they never absorb more
/// than the count in total, then ALL that are left are lost at the end of the enemy turn if any was spent since the last one
/// (with the <see cref="RingScatter"/> visual). With <see cref="SuperFormPower"/>, that protection can be turned
/// off and back on from the Emerald wheel; without it, it's always on.
/// Rings only last for the fight: whatever is left at the end of it is simply gone (no more Gold since 2026-12-12).
/// Since 2026-11-30 they're only gained in the Act 4 Architect fight: his starting Rings, damaging him, and the Chaos
/// Emeralds' Act 4 shrine. (Emerald Powers, Elite / Boss hits and the Yellow Emerald no longer give any.)
/// Shown in the top bar (<see cref="RingTopBar"/>), as a gauge above the head (<see cref="RingGauge"/>) and on the health bar (<see cref="RingHealthBarPatch"/>).
/// </summary>
public sealed class Rings : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // The old top bar Ring icon (when Rings were Gold)
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;

    private const string AbsorbedVar = "Absorbed";

    // 1 once the Rings absorbed damage: they'll all be lost at the end of the enemy turn (also read by the tooltip)
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(AbsorbedVar, 0)];

    private bool HasAbsorbed
    {
        get => DynamicVars[AbsorbedVar].IntValue > 0;
        set => DynamicVars[AbsorbedVar].BaseValue = value ? 1 : 0;
    }

    /// <summary>What the Rings absorb of the hit being resolved: spent once it's dealt.</summary>
    private int _absorbing;

    /// <summary>
    /// The round each creature last ran out of Rings in, per fight: the ones it gains later in that round are lost with the
    /// rest, as if the stack had never reached 0.
    /// </summary>
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<Creature, int>> RanOutIn = new();

    public static int Get(Creature? creature) => creature?.GetPowerAmount<Rings>() ?? 0;

    /// <summary>Whether this creature's Rings protect it right now (logic and visuals).</summary>
    public static bool IsProtecting(Creature creature) =>
        creature.IsAlive && Get(creature) > 0 && creature.GetPower<SuperFormPower>() is not { ProtectionOn: false };

    /// <summary>The Rings gauge's hover tip (<see cref="RingGauge"/>), with the current amount.</summary>
    public HoverTip CreateGaugeHoverTip()
    {
        var description = SmartDescription;
        DynamicVars.AddTo(description);
        return new HoverTip(this, description.GetFormattedText(), true);
    }

    public static async Task Gain(PlayerChoiceContext choiceContext, Creature creature, decimal amount)
    {
        if (amount <= 0 || creature.IsDead || creature.CombatState is null) return;
        await PowerCmd.Apply<Rings>(choiceContext, creature, amount, creature, null);
        if (creature.CombatState is { } combat && creature.GetPower<Rings>() is { } rings
            && RanOutIn.TryGetValue(combat, out var rounds) && rounds.TryGetValue(creature, out var round) && round == combat.RoundNumber)
        {
            rings.HasAbsorbed = true;
        }
    }

    /// <summary>Creatures taking Emerald Challenge damage right now (<see cref="ChallengeDamage"/>).</summary>
    private static readonly HashSet<Creature> ChallengeTargets = [];

    /// <summary>Deals an Emerald Challenge's damage to <paramref name="target"/>: Rings reduce it like attack damage.</summary>
    public static async Task<T> ChallengeDamage<T>(Creature target, Func<Task<T>> damage)
    {
        var added = ChallengeTargets.Add(target);
        try { return await damage(); }
        finally { if (added) ChallengeTargets.Remove(target); }
    }

    // Spends nothing: on beta, this runs several times per hit, and for damage previews
#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner || amount <= 0 || dealer == Owner || !IsProtecting(Owner)) return amount;
        if (!props.IsPoweredAttack() && !ChallengeTargets.Contains(target)) return amount;
        var absorbed = Math.Min(amount, Amount);
#if STS2_BETA
        if (timing == DamagePreviewTiming.None)
#endif
            _absorbing = (int)Math.Ceiling(absorbed);
        return amount - absorbed;
    }

    // Only real damage that the Rings reduced gets here
    public override async Task AfterModifyingHpLostAfterOsty()
    {
        var spent = Math.Min(_absorbing, Amount);
        _absorbing = 0;
        if (spent <= 0) return;
        HasAbsorbed = true;
        Flash();

        var owner = Owner;
        if (spent == Amount)
        {
            if (owner.CombatState is { } combat) RanOutIn.GetOrCreateValue(combat)[owner] = combat.RoundNumber;
            RingScatter.Play(owner, spent);
        }
        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, -spent, null, null);
    }

    /// <summary>
    /// The end of the turn, for the Rings, is the end of the enemy turn: challenges also hit during the player's turn, and
    /// losing them before the enemies attack would make them useless.
    /// </summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || !HasAbsorbed) return;
        RingScatter.Play(Owner, Amount);
        await PowerCmd.Remove(this);
    }
}

/// <summary>
/// UNUSED since 2026-11-30 (the user dropped Ring Lockout; kept in case it comes back, nothing applies it any more).
/// Ring Lockout (since 2026-11-29): a debuff you get when an unblocked hit makes you lose your Rings
/// (<see cref="Rings.AfterModifyingHpLostAfterOsty"/>). While you have it you can't gain Rings in any way: it zeroes
/// every Rings application or increase (<see cref="TryModifyPowerAmountReceived"/>), and <see cref="Rings.Gain"/> skips it.
/// It lasts 1 turn, +1 for each earlier lockout of that creature this fight; it ticks down like Weak (end of the
/// enemy turn, skipping the tick of the enemy turn it was applied in).
/// </summary>
public sealed class RingLockout : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => RingVisuals.RingLockoutIconPath;
    public override string CustomBigIconPath => RingVisuals.RingLockoutIconPath;


    /// <summary>How many times each creature lost its Rings to a hit, per fight (keyed by the fight's combat state).</summary>
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<Creature, int>> TimesLockedOut = new();

    /// <summary>Real game path only: called once the Rings lost to a hit are removed.</summary>
    public static async Task ApplyAfterRingLoss(Creature creature)
    {
        if (creature.IsDead || creature.CombatState is not { } combatState) return;

        var counts = TimesLockedOut.GetOrCreateValue(combatState);
        var previous = counts.GetValueOrDefault(creature);
        counts[creature] = previous + 1;

        await PowerCmd.Apply<RingLockout>(new ThrowingPlayerChoiceContext(), creature, 1 + previous, null, null);
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        if (target != Owner || canonicalPower is not Rings || amount <= 0)
        {
            modifiedAmount = amount;
            return false;
        }
        modifiedAmount = 0m;
        return true;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy) await PowerCmd.TickDownDuration(this);
    }
}
