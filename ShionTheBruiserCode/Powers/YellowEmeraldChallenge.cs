using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Yellow challenge (on each player, since 2026-12-02): at the start of your turn (after the draw), a random card in your
/// Hand costs 1 more this turn, once per stack. Only cards with a real cost (no X-cost or unplayable ones); each repeat
/// picks a card not picked yet while there is one.
/// </summary>
public class YellowEmeraldChallenge : EmeraldChallengePower
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Yellow;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Owner.IsDead || CombatManager.Instance.IsOverOrEnding) return Task.CompletedTask;

        var options = PileType.Hand.GetPile(player).Cards
            .Where(c => !c.EnergyCost.CostsX && !c.Keywords.Contains(CardKeyword.Unplayable)
                        && c.EnergyCost.GetWithModifiers(CostModifiers.All) >= 0)
            .ToList();
        var picked = new HashSet<CardModel>();
        for (var i = 0; i < Amount && options.Count > 0; i++)
        {
            var fresh = options.Where(c => !picked.Contains(c)).ToList();
            var card = player.RunState.Rng.CombatCardSelection.NextItem(fresh.Count > 0 ? fresh : options);
            if (card is null) break;
            if (i == 0) Flash();
            picked.Add(card);
            card.EnergyCost.AddThisTurn(1);
            // A spinning Ring above it this turn (visual only)
            EmeraldChallengeVfx.MarkYellow(card, CombatState.RoundNumber);
        }
        return Task.CompletedTask;
    }
}
