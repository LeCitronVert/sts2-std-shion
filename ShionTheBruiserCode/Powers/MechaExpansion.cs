using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Mecha Expansion Pack: the Strength and Dexterity it gave are taken back when this runs out.
/// Amount = turns left (ticks down at the start of each of your turns; gone at the start of the turn after the last one).
/// One instance per play, each remembering its own bonus.
/// </summary>
public class MechaExpansion : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    public int StrengthBonus { get; set; }
    public int DexterityBonus { get; set; }

    /// <summary>Gives the Strength and Dexterity now, and the timer that takes them back.</summary>
    public static async Task Apply(PlayerChoiceContext choiceContext, Creature target, int turns, int strength, int dexterity, Creature applier, CardModel source)
    {
        if (turns <= 0) return;
        if (strength != 0) await PowerCmd.Apply<StrengthPower>(choiceContext, target, strength, applier, source);
        if (dexterity != 0) await PowerCmd.Apply<DexterityPower>(choiceContext, target, dexterity, applier, source);

        var timer = (MechaExpansion)ModelDb.Power<MechaExpansion>().ToMutable();
        timer.StrengthBonus = strength;
        timer.DexterityBonus = dexterity;
        await PowerCmd.Apply(choiceContext, timer, target, turns, applier, source);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player) return;
        if (Amount <= 1)
        {
            if (StrengthBonus != 0) await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -StrengthBonus, Owner, null);
            if (DexterityBonus != 0) await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, -DexterityBonus, Owner, null);
        }
        await PowerCmd.TickDownDuration(this);
    }
}
