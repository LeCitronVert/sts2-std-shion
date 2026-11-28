using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Rings: a buff of their own (no longer the player's Gold). Since 2026-11-28: unblocked attack damage you take is reduced
/// by your Ring count (they aren't spent). When some of it still gets through, your Rings are divided by
/// <see cref="StrifeConfig.RingsDivisorOnHit"/> (rounded down). Other damage (HP loss, powers, your own) isn't affected.
/// With <see cref="SuperFormPower"/>, that protection can be turned off and back on from the Emerald wheel; without it,
/// it's always on.
/// Rings only last for the fight: whatever is left when a fight is won becomes Gold (<see cref="RingsToGoldSingleton"/>).
/// Gained from Emerald Powers, Yellow Emerald (Slow), the Architect fight and the Chaos Emeralds' Act 4 shrine.
/// Shown in the top bar (<see cref="RingTopBar"/>) and on the health bar (<see cref="RingHealthBarPatch"/>).
/// </summary>
public sealed class Rings : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // The old top bar Ring icon (when Rings were Gold)
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Divisor", StrifeConfig.RingsDivisorOnHit)];

    /// <summary>Some attack damage got through this hit: the Rings are divided once it's resolved.</summary>
    private bool _pendingDivide;

    public static int Get(Creature? creature) => creature?.GetPowerAmount<Rings>() ?? 0;

    /// <summary>Whether this creature's Rings protect it right now (logic and visuals).</summary>
    public static bool IsProtecting(Creature creature) =>
        creature.IsAlive && Get(creature) > 0 && creature.GetPower<SuperFormPower>() is not { ProtectionOn: false };

    public static async Task Gain(PlayerChoiceContext choiceContext, Creature creature, decimal amount)
    {
        if (amount <= 0 || creature.IsDead || creature.CombatState is null) return;
        await PowerCmd.Apply<Rings>(choiceContext, creature, amount, creature, null);
    }

    // Only called by real damage (not by previews), so tracking the hit here is safe
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || amount <= 0 || dealer == Owner || !props.IsPoweredAttack() || !IsProtecting(Owner)) return amount;

        var left = Math.Max(0m, amount - Amount);
        if (left > 0) _pendingDivide = true;
        return left;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (!_pendingDivide) return;
        _pendingDivide = false;
        Flash();
        var remaining = Amount / StrifeConfig.RingsDivisorOnHit;
        if (remaining <= 0) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, remaining - Amount, null, null);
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
