using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// From Helplessness. When you play an Attack or gain a buff, also gains 1 (2) charge.
/// Played: draw cards until your Hand is full, and gain Energy equal to the charges.
/// At 12 charges, transforms into The Will to Fight. Exhaust. Retain.
/// </summary>
public class ShionAwakening() : ShionChargingCard(1, CardType.Skill, CardRarity.Event, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(ChargesVar, 0),
        new DynamicVar(GainVar, 1),
        new DynamicVar(GoalVar, 12),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<ShionTheWillToFight>(IsUpgraded),
        HoverTipFactory.ForEnergy(this),
    ];

    protected override CardModel NextCard => ModelDb.Card<ShionTheWillToFight>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var missing = CardPile.MaxCardsInHand - PileType.Hand.GetPile(Owner).Cards.Count;
        if (missing > 0) await CardPileCmd.Draw(choiceContext, missing, Owner);
        if (Charges > 0) await PlayerCmd.GainEnergy(Charges, Owner);
    }
}
