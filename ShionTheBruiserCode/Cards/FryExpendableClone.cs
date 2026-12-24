using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Deal damage equal to the total Star cost of the cards in your Hand to ALL enemies. Exhaust your Hand. Draw 3 (5) cards.
/// </summary>
public class FryExpendableClone() : FryTheCommanderCard(1,
    CardType.Attack, CardRarity.Rare,
    TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => card.CombatState is null ? 0 : HandStarCost(card)),
        new CardsVar(3),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    /// <summary>Total Star cost of the other cards in the Hand (X counts as 0).</summary>
    private static int HandStarCost(CardModel card) => PreviewHelper.OtherCardsInHand(card)
        .Where(c => !c.HasStarCostX)
        .Sum(c => Math.Max(c.GetStarCostWithModifiers(), 0));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is null) return;

        if (HandStarCost(this) > 0)
        {
            await DamageCmd.Attack(DynamicVars.CalculatedDamage)
                .FromCard(this, play)
                .TargetingAllOpponents(CombatState)
                .WithHitFx("vfx/vfx_heavy_blunt")
                .Execute(choiceContext);
        }

        foreach (var card in PreviewHelper.OtherCardsInHand(this))
        {
            await CardCmd.Exhaust(choiceContext, card);
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(2M);
    }
}
