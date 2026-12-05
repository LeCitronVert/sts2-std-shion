using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Critical;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Master Ball (any character). Given to Shion's teammates by Shadow Resurgence (Events/ShadowResurgence.cs).
/// "When another player with Abby summoned deals a Critical Hit, she grants you 1 Vigor, 1 Block and heals you
/// for 1 HP." Once per critical hit (per hit of a multi-hit attack).
/// It used to be Shion's Orobas relic (Abby the Absol + two cards, -20 Max HP); since 2026-12-05 Orobas doesn't
/// offer it any more.
/// Vigor goes straight to VigorPower: the owner isn't the one attacking, so it can't get caught by the attack in
/// progress (memory "vigor-mid-attack" only concerns the attacker's own Vigor).
/// </summary>
[Pool(typeof(EventRelicPool))]
public class MasterBall : ShionTheBruiserRelic, IOnCriticalHitListener
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<VigorPower>(1m),
        new BlockVar(1, ValueProp.Unpowered),
        new HealVar(1),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<VigorPower>(),
        ..HoverTipFactory.FromRelic<AbbyTheAbsol>(),
    ];

    public async Task OnCriticalHit(Creature attacker, Creature target, DamageResult damageResult, ValueProp props,
        CardModel? sourceCard, PlayerChoiceContext? choiceContext)
    {
        if (attacker == Owner.Creature || Owner.Creature.IsDead) return;
        if (attacker.Player?.PlayerCombatState?.GetPet<AbbyMonster>() == null) return;

        Flash();
        var context = choiceContext ?? new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<VigorPower>(context, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, null);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}
