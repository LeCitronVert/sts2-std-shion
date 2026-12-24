using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// If you end your turn with Block, you can't lose HP until your next turn (a <see cref="TemporaryHardenedShell"/> of 0).
/// Lasts X turns, this one included. Checked once the turn is over, so Block gained by end of turn effects counts.
/// </summary>
public class BlockingStopsAllDamage : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.IsDead) return;

        if (Owner.Block > 0)
        {
            var shell = (TemporaryHardenedShell)ModelDb.Power<TemporaryHardenedShell>().ToMutable();
            shell.Cap = 0;
            await PowerCmd.Apply(choiceContext, shell, Owner, 1, Owner, null);
        }
        await PowerCmd.Decrement(this);
    }
}
