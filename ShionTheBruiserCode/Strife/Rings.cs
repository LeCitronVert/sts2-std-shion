using BaseLib.Abstracts;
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
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Rings: a buff of their own (not the player's Gold). Since 2026-11-30 (back to the 11-28 rule): unblocked attack damage
/// you take is reduced by your Ring count. Since 2026-12-03, you lose as many Rings as the damage they prevented (instead of
/// being divided by 10 when damage got through), with the <see cref="RingScatter"/> visual for the lost ones. Since 2026-12-08,
/// all damage from Emerald Challenges (Cyan, Grey: <see cref="ChallengeDamage"/>) is also reduced, Unblockable or not. Other damage (HP loss, powers, your own) isn't affected. With <see cref="SuperFormPower"/>, that protection can
/// be turned off and back on from the Emerald wheel; without it, it's always on.
/// Rings only last for the fight: whatever is left when a fight is won becomes Gold (<see cref="RingsToGoldSingleton"/>).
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

    /// <summary>Damage the Rings prevented this hit: that many Rings are lost once it's resolved.</summary>
    private int _pendingLoss;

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

    // Only called by real damage (not by previews), so tracking the hit here is safe
#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner || amount <= 0 || dealer == Owner || !IsProtecting(Owner)) return amount;
        if (!props.IsPoweredAttack() && !ChallengeTargets.Contains(target)) return amount;

        var available = Amount - _pendingLoss;
        if (available <= 0) return amount;
        var prevented = Math.Min(amount, available);
        // Damage previews (beta) run this too: show the protection, but only real damage spends Rings
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        if (preview) return amount - prevented;
        _pendingLoss += (int)Math.Ceiling(prevented);
        return amount - prevented;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (_pendingLoss <= 0) return;
        var lost = Math.Min(_pendingLoss, Amount);
        _pendingLoss = 0;
        Flash();
        var remaining = Amount - lost;
        RingScatter.Play(Owner, lost);
        if (remaining <= 0) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, remaining - Amount, null, null);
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

/// <summary>
/// When a fight is won, each player's leftover Rings become Gold.
/// AfterCombatEnd (victory only) runs before Player.AfterCombatEnd() removes the powers (see BloodCarryOverSingleton).
/// </summary>
public class RingsToGoldSingleton() : CustomSingletonModel(HookType.Combat)
{
    public override async Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players)
        {
            var rings = Rings.Get(player.Creature);
            if (rings > 0 && player.Creature.IsAlive) await PlayerCmd.GainGold(rings, player);
        }
    }
}
