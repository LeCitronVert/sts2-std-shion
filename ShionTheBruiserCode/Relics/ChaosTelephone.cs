using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// No effect of its own: it unlocks Act 4 (<see cref="Strife.StrifeRun.IsStrifeUnlocked"/>) when every player holds one
/// at the end of Act 3. Added to the rewards of a won Emerald Challenge (<see cref="Cards.SpecialStage"/>) when the
/// owner had all seven Emeralds unlocked in their save when they Sought.
/// EventRelicPool never feeds random relic drops, so it can't be found anywhere else.
/// </summary>
[Pool(typeof(EventRelicPool))]
public class ChaosTelephone : ShionTheBruiserRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;
}
