using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

public class Dragonsong : ShionTheBruiserPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

#if STS2_BETA
    public override Decimal ModifyHpLostAfterOsty(Creature target, Decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override Decimal ModifyHpLostAfterOsty(Creature target, Decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner) return amount;
        var amountOfBuffs = Math.Min(ShionMechanicsHelper.GetDragonUniqueBuffCount(target), Amount);

        // Visual only, and only for real damage: on the beta, damage previews run this too
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        if (!preview && amountOfBuffs > 0 && amount > 0) ShionVfx.FlashDragonsong(target);

        return Math.Max(0M, amount - amountOfBuffs);
    }
}