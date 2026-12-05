using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Healing Winds: your next X Valkyr Strikes heal EVERY player instead of dealing damage (the heal is the Strike's damage,
/// 6 + Recon). Used up one at a time in <see cref="Helper.FryMechanicsHelper.ValkyrStrike"/>.
/// </summary>
public class HealingWinds : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.ValkyrStrike)];

    public async Task UseOne(PlayerChoiceContext choiceContext)
    {
        Flash();
        if (Amount <= 1) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(choiceContext, this, -1, Owner, null, true);
    }
}
