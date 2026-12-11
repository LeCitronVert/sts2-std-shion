using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

public class RingMonitor() : ShionTheBruiserRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Common;

    public const int BlockChance = 20;
    public const int BlockAmount = 2;
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("BlockChance", BlockChance),
        new DynamicVar("BlockAmount", BlockAmount)
    ];

#if STS2_BETA
    public override Decimal ModifyHpLostAfterOsty(Creature target, Decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override Decimal ModifyHpLostAfterOsty(Creature target, Decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner.Creature) return amount;
        // Damage previews (beta) run this too: never roll (RNG) or flash for them; the block is a chance, so not shown
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        if (preview) return amount;
        
        var roll = Owner.RunState.Rng.Niche.NextFloat();
        var odds = BlockChance / 100f;
        
        var isBlocked = roll < odds;
        
        if (isBlocked) Flash();
        
        return isBlocked ? Math.Max(0, amount - BlockAmount) : amount;
    }
}