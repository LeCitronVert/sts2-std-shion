using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Whenever you increase the Star cost of a card (Overheating), Argue as much, X times.
/// </summary>
public class ImprovisedArmour : FryTheCommanderPower, IFryListener
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.Argue)];

    public async Task AfterStarCostIncreased(PlayerChoiceContext choiceContext, CardModel card, int amount)
    {
        if (card.Owner.Creature != Owner) return;

        Flash();
        for (var i = 0; i < Amount; i++)
        {
            await FryMechanicsHelper.Argue(choiceContext, Owner, amount, null);
        }
    }
}
