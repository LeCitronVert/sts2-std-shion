using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// From The Will to Fight. Deal 1 damage to ALL enemies X times, plus the charges it came with. Exhaust (upgraded: no
/// Exhaust). Retain. An Energy Attack, with Hyperbeam's beam.
/// </summary>
public class ShionSuperKamehameha() : ShionChargeCard(0, CardType.Attack, CardRarity.Event, TargetType.AllEnemies)
{
    protected override bool HasEnergyCostX => true;

    protected override HashSet<CardTag> CanonicalTags => [ShionCardTags.Energy];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(1),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((model, _) => ((ShionSuperKamehameha)model).Charges),
        new DynamicVar(ChargesVar, 0),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var hits = ResolveEnergyXValue();
        if (hits <= 0 || CombatState is not { } combat) return;
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combat)
            .WithHitCount(hits)
            .WithEnergyBeam(this)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}
