using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Variables;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

public class ShionDragonSmash() : ShionTheBruiserCard(0,
    CardType.Attack, CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(3),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((model, _) => ShionMechanicsHelper.GetDragonUniqueBuffCount(model.Owner.Creature)),
    ];
    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;
        var xAmount = UntelegraphAttacks.ActualHits(this, card.ResolveEnergyXValue());
        if (xAmount <= 0) return;
        
        ArgumentNullException.ThrowIfNull(play.Target);
        // The first strike sends the target flying (no damage), then each hit is a bounce off a screen edge
        // and the last one slams it back in its place. The hit VFX play on each collision.
        await DamageCmd.Attack(card.DynamicVars.CalculatedDamage)
            .FromCard(card, play)
            .Targeting(play.Target)
            .WithHitCount(xAmount)
            .WithDragonSmash(play.Target, xAmount)
            .Execute(choiceContext);
        CreatureMotion.ReturnHome(play.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.ExtraDamage.UpgradeValueBy(1);
    }
}