using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// The first Amount Attacks you play each turn refund the Energy spent on them and draw 1 card each. Limited, or a deck
/// full of Attacks could go on forever. The icon shows how many are left this turn.
/// </summary>
public class TheWillToFight : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private const int CardsDrawn = 1;

    public override int DisplayAmount => Math.Max(0, Amount - _usedThisTurn);

    private int _usedThisTurn;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Player is not { } player || cardPlay.Card.Owner != player || cardPlay.Card.Type != CardType.Attack
            || !cardPlay.IsFirstInSeries || DisplayAmount <= 0) return;
        _usedThisTurn++;
        InvokeDisplayAmountChanged();
        Flash();
        if (cardPlay.Resources.EnergySpent > 0) await PlayerCmd.GainEnergy(cardPlay.Resources.EnergySpent, player);
        await CardPileCmd.Draw(choiceContext, CardsDrawn, player);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner)) return Task.CompletedTask;
        _usedThisTurn = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }
}
