using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// The first X Stars you spend in a turn each give 1 energy.
/// </summary>
public class RecycledAnimation : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private int _starsCountedThisTurn;

    public override async Task AfterStarsSpent(int amount, Player spender)
    {
        if (spender != Owner.Player || amount <= 0) return;

        var energy = Math.Min(amount, (int)Amount - _starsCountedThisTurn);
        if (energy <= 0) return;

        _starsCountedThisTurn += energy;
        Flash();
        await PlayerCmd.GainEnergy(energy, spender);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == Owner.Side) _starsCountedThisTurn = 0;
        return Task.CompletedTask;
    }
}
