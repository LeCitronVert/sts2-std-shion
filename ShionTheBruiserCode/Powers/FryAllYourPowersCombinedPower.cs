using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Whenever you gain Block from your Valkyr Block Requests, ALL players gain Block as well.
/// Applied in <see cref="Helper.FryMechanicsHelper.ValkyrsBlock"/>. Doesn't stack (several copies give it once).
/// </summary>
public class FryAllYourPowersCombinedPower : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>Flashes the icon (from the Valkyr Block helper).</summary>
    public void Trigger() => Flash();

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.ValkyrBlock)];
}
