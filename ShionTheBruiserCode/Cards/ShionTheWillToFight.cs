using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// From Awakening. The first 3 Attacks you play each turn refund their Energy cost and make you draw 1 card (<see cref="TheWillToFight"/>).
/// When you play an Attack or gain a buff, this card also gains 1 (2) charge. At 20 charges, transforms into Super Kamehameha.
/// Retain.
/// </summary>
public class ShionTheWillToFight() : ShionChargingCard(0, CardType.Power, CardRarity.Event, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<TheWillToFight>(3),
        new DynamicVar(ChargesVar, 0),
        new DynamicVar(GainVar, 1),
        new DynamicVar(GoalVar, 20),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<ShionSuperKamehameha>(IsUpgraded)];

    protected override CardModel NextCard => ModelDb.Card<ShionSuperKamehameha>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await PowerCmd.Apply<TheWillToFight>(choiceContext, Owner.Creature, DynamicVars[nameof(TheWillToFight)].BaseValue, Owner.Creature, this);
    }
}
