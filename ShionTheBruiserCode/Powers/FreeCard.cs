using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>Your next card costs 0, whatever its type. Same rules as the game's Free Attack, Skill and Power.</summary>
public class FreeCard : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private bool Applies(CardModel card) =>
        card.Owner.Creature == Owner && card.Pile?.Type is (PileType.Hand or PileType.Play);

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (!Applies(card)) return false;
        modifiedCost = 0m;
        return true;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // Replays are part of the same card
        if (cardPlay.IsFirstInSeries && Applies(cardPlay.Card)) await PowerCmd.Decrement(this);
    }
}
