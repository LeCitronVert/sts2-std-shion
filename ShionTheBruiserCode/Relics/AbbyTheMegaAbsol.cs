using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Abby, the Mega Absol. Shion's reward for rescuing Abby in Shadow Resurgence (Events/ShadowResurgence.cs).
/// Abby the Absol, plus: whenever Abby repeats a Critical hit, she grants you 3 Block and heals you 1 HP.
/// Replaces Abby the Absol when obtained (one Abby only).
/// </summary>
[Pool(typeof(EventRelicPool))]
public class AbbyTheMegaAbsol : AbbyTheAbsol
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        ..base.CanonicalVars,
        new BlockVar(3, ValueProp.Unpowered),
        new HealVar(1),
    ];

    public override async Task AfterObtained()
    {
        await base.AfterObtained();
        // She mega evolves: the regular Abby goes away
        foreach (var abby in Owner.Relics.Where(r => r.GetType() == typeof(AbbyTheAbsol)).ToList())
        {
            await RelicCmd.Remove(abby);
        }
    }

    protected override async Task SummonPet()
    {
        await PlayerCmd.AddPet<MegaAbbyMonster>(Owner);
    }

    protected override async Task AfterAbbyRepeated(PlayerChoiceContext? choiceContext)
    {
        if (Owner.Creature.IsDead) return;
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}
