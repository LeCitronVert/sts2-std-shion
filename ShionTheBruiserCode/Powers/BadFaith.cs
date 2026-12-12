using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Each turn, the first X HP you should lose are not lost. You gain Damage Debt instead.
/// (Like Hardened Shell, but the other way around.)
/// Runs in the AfterOsty phase so summons that take unblocked damage for the owner (Osty, or anything using
/// ModifyUnblockedDamageTarget) absorb it first; only damage that reaches the owner becomes Damage Debt.
/// Still runs before the vanilla Buffer (AfterOstyLate).
/// </summary>
public class BadFaith : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override int DisplayAmount => Math.Max(0, Amount - _absorbedThisTurn);

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DamageDebt>()];

    private int _absorbedThisTurn;
    private int _pendingDebt;

#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner || amount <= 0 || FryMechanicsHelper.IsPayingDebt) return amount;

        var absorbed = (int)Math.Min(amount, DisplayAmount);
        if (absorbed <= 0) return amount;
        // Damage previews (beta) run this too: show the absorption, but only real damage builds the debt
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        if (preview) return amount - absorbed;

        // Assigned, never added up: on beta, a real hit runs this twice
        _pendingDebt = absorbed;
        return amount - absorbed;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (_pendingDebt <= 0) return;

        var debt = _pendingDebt;
        _pendingDebt = 0;
        _absorbedThisTurn += debt;
        Flash();
        InvokeDisplayAmountChanged();
        await MegaCrit.Sts2.Core.Commands.PowerCmd.Apply<DamageDebt>(new ThrowingPlayerChoiceContext(), Owner, debt, Owner, null);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == Owner.Side)
        {
            _absorbedThisTurn = 0;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }
}
