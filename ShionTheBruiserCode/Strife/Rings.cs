using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Rings: a buff of their own (not the player's Gold). Since 2026-11-29 (Sonic-style): with at least 1 Ring, an attack
/// hit that would make you lose HP makes you lose none; you lose ALL your Rings instead, however much damage it was.
/// Other damage (HP loss, powers, your own) isn't affected. With <see cref="SuperFormPower"/>, that protection can be
/// turned off and back on from the Emerald wheel; without it, it's always on.
/// The Emerald passives spend their Ring cost each time they apply (<see cref="Spend"/>), and it goes up by 1 each time.
/// Rings only last for the fight: whatever is left when a fight is won becomes Gold (<see cref="RingsToGoldSingleton"/>).
/// Gained from Emerald Powers, the Chaos Emeralds (damage in Elite / Boss fights), Yellow Emerald (Slow), the Architect
/// fight and the Chaos Emeralds' Act 4 shrine.
/// Shown in the top bar (<see cref="RingTopBar"/>) and on the health bar (<see cref="RingHealthBarPatch"/>).
/// </summary>
public sealed class Rings : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // The old top bar Ring icon (when Rings were Gold)
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;

    /// <summary>This hit was absorbed: every Ring is lost once it's resolved.</summary>
    private bool _pendingLoseAll;

    public static int Get(Creature? creature) => creature?.GetPowerAmount<Rings>() ?? 0;

    /// <summary>Whether this creature's Rings protect it right now (logic and visuals).</summary>
    public static bool IsProtecting(Creature creature) =>
        creature.IsAlive && Get(creature) > 0 && creature.GetPower<SuperFormPower>() is not { ProtectionOn: false };

    public static async Task Gain(PlayerChoiceContext choiceContext, Creature creature, decimal amount)
    {
        if (amount <= 0 || creature.IsDead || creature.CombatState is null) return;
        await PowerCmd.Apply<Rings>(choiceContext, creature, amount, creature, null);
    }

    /// <summary>
    /// Spends <paramref name="amount"/> Rings if the creature has that many; returns whether it did. Real game paths only
    /// (never from a Modify*/preview hook).
    /// </summary>
    public static async Task<bool> Spend(PlayerChoiceContext choiceContext, Creature creature, int amount)
    {
        if (amount <= 0) return true;
        if (creature.GetPower<Rings>() is not { } rings || rings.Amount < amount) return false;
        RingScatter.Play(creature, amount);
        if (rings.Amount == amount) await PowerCmd.Remove(rings);
        else await PowerCmd.ModifyAmount(choiceContext, rings, -amount, null, null);
        return true;
    }

    // Only called by real damage (not by previews), so tracking the hit here is safe
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || amount <= 0 || dealer == Owner || !props.IsPoweredAttack() || !IsProtecting(Owner)) return amount;

        _pendingLoseAll = true;
        return 0m;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (!_pendingLoseAll) return;
        _pendingLoseAll = false;
        Flash();
        RingScatter.Play(Owner, Amount);
        await PowerCmd.Remove(this);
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
