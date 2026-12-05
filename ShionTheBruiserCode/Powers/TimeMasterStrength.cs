using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>Time Master: gain X Strength this turn.</summary>
public class TimeMasterStrength : CustomTemporaryPowerModelWrapper<FryTimeMaster, StrengthPower>;
