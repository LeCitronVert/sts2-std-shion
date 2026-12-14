using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Blue challenge (on each player, since 2026-12-02): Exhaust the first (stacks) Attacks or Skills you play each turn
/// (since 2026-12-08, other card types don't count). Replays don't count again. A blue emerald shows on the cards in
/// Hand that would be Exhausted (<see cref="Visuals.ChallengeCardOverlays"/>). The result pile is changed in the pure
/// ModifyCardPlayResultLocation hook (before BeforeCardPlayed, too late for ExhaustOnNextPlay): the play being resolved
/// isn't in the history yet there, so the plays already in it this turn are the ones before it.
/// </summary>
public class BlueEmeraldChallenge : EmeraldChallengePower
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Blue;

    /// <summary>How many cards will still be Exhausted this turn.</summary>
    public override int DisplayAmount => Math.Max(0, Amount - CardsPlayedThisTurn());

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location)
    {
        if (card.Owner != Owner.Player || !Counts(card) || location.pileType is PileType.None or PileType.Exhaust) return location;
        if (CardsPlayedThisTurn() >= Amount) return location;
        return location with { pileType = PileType.Exhaust };
    }

    public override Task AfterModifyingCardPlayResultLocation(CardModel card, CardLocation location)
    {
        Flash();
        return Task.CompletedTask;
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power == this) InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player) InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player) InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    private int CardsPlayedThisTurn()
    {
        if (!CombatManager.Instance.IsInProgress) return 0;
        return CombatManager.Instance.History.CardPlaysStarted
            .Count(e => e.Actor == Owner && e.CardPlay.IsFirstInSeries && Counts(e.CardPlay.Card) && e.HappenedThisTurn(CombatState));
    }

    private static bool Counts(CardModel card) => card.Type is CardType.Attack or CardType.Skill;

    /// <summary>
    /// Read-only (visuals): whether playing that card from its owner's Hand now would Exhaust it.
    /// </summary>
    public static bool WillExhaust(CardModel? card)
    {
        if (card is not { IsMutable: true } || !Counts(card) || card.Pile?.Type != PileType.Hand) return false;
        if (card.Owner?.Creature?.GetPower<BlueEmeraldChallenge>() is not { } challenge || !CombatManager.Instance.IsInProgress) return false;
        if (card.Keywords.Contains(CardKeyword.Exhaust)) return false;
        return challenge.CardsPlayedThisTurn() < challenge.Amount;
    }
}
