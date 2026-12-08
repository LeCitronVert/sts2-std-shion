using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// The next (Amount) times you Blood Bend X, ALL enemies lose X HP, and you gain X Vigor next turn (one stack used each time).
/// </summary>
public class RecallBlood : SeelsTheRecklessPower, ISeelsListener
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    public async Task AfterBloodBend(PlayerChoiceContext choiceContext, Player player, int x, CardModel? source)
    {
        if (player != Owner.Player || x <= 0 || Owner.CombatState is null) return;

        // Used up: one stack per Blood Bend
        Flash();
        await PowerCmd.Decrement(this);
        await CreatureCmd.Damage(choiceContext, Owner.CombatState.HittableEnemies.ToList(), x, ValueProp.Unblockable | ValueProp.Unpowered, Owner, null, null);
        await PowerCmd.Apply<VigorNextTurn>(choiceContext, Owner, x, Owner, null);
    }
}
