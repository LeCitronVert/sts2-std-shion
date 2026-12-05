using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// At the end of your turn, if you have not played any Attack this turn, reduce the Star cost of ALL cards in your Hand
/// by X until played (Cool Down X). Runs before the Hand is discarded, so Retained cards keep the discount.
/// </summary>
public class MeditationPowerup : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.CoolDown)];

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player) return Task.CompletedTask;
        if (FryMechanicsHelper.PlayedAttackThisTurn(player)) return Task.CompletedTask;

        Flash();
        FryMechanicsHelper.CoolDown(player, Amount);
        return Task.CompletedTask;
    }
}
