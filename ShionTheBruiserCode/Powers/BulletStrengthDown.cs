using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>Strength lost this turn by a Vulnerable enemy the Bullet passive (<see cref="EmeraldBullet"/>) owner attacked.</summary>
public class BulletStrengthDown : CustomTemporaryPowerModelWrapper<EmeraldBullet, StrengthPower>
{
    protected override bool InvertInternalPowerAmount => true;
}
