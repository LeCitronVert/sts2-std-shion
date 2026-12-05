using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>Time Master: ALL enemies lose X Strength this turn.</summary>
public class TimeMasterStrengthDown : CustomTemporaryPowerModelWrapper<FryTimeMaster, StrengthPower>
{
    protected override bool InvertInternalPowerAmount => true;
}
