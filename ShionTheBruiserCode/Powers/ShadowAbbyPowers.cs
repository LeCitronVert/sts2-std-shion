using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

// Shadow Abby's fight (Events/ShadowResurgence.cs, Monsters/ShadowAbby.cs).

/// <summary>
/// On Shadow Abby: the turns left before she comes back to her senses (3, like the Battleworn Dummy's time limit).
/// Neither a buff nor a debuff. She has infinite HP: she never loses any.
/// The rescue itself happens right after her third attack (<see cref="Monsters.ShadowAbby"/>).
/// Icon: Abby the Absol's relic icon (spec: with a purple tint, see MISSING_IMAGES.tsv).
/// </summary>
public class ShadowResurgencePower : ShionTheBruiserPower
{
    private static string RelicIconPath => "abby_the_absol.png".RelicImagePath();

    public override string CustomPackedIconPath => RelicIconPath;
    public override string CustomBigIconPath => RelicIconPath;

    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Counter;

#if STS2_BETA
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
        =>
        target == Owner ? 0m : amount;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.IsDead || Amount <= 1) return;
        await PowerCmd.Decrement(this);
    }
}

/// <summary>
/// On Shadow Abby: "If Abby deals unblocked attack damage, she gains 1 Vigor next turn." Counted per hit.
/// Vanilla Vigor never wears off on a monster (it only tracks attacks from cards), so this power does it: at the end of
/// each enemy turn (her attack is done), her Vigor is removed and the Vigor she earned this turn is applied for the
/// next one. Icon: the Critical Hit icon.
/// </summary>
public class SuperLuckPower : ShionTheBruiserPower
{
    private static string CritIconPath => "shion_crit_tracker_power.png".PowerImagePath();

    public override string CustomPackedIconPath => CritIconPath;
    public override string CustomBigIconPath => CritIconPath;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    private class Data
    {
        public int earned;
    }

    protected override object InitInternalData() => new Data();

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return Task.CompletedTask;
        GetInternalData<Data>().earned++;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.IsDead) return;
        var data = GetInternalData<Data>();
        var earned = data.earned;
        data.earned = 0;

        if (Owner.GetPower<VigorPower>() is { } used) await PowerCmd.Remove(used);
        if (earned > 0)
        {
            Flash();
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner, earned, Owner, null);
        }
    }
}
