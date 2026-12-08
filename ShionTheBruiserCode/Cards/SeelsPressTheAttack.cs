using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enchantments;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Play a copy of every Attack you played this turn that cost less energy than this card (energy actually paid:
/// X-cost = X, free/autoplayed = 0; replays count once). The copies are Exhausted. Exhaust (upgraded: no Exhaust).
/// </summary>
public class SeelsPressTheAttack() : SeelsTheRecklessCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is null) return;
        var cost = play.Resources.EnergySpent;

        var attacks = CombatManager.Instance.History.CardPlaysFinished
            .Where(e => e.HappenedThisTurn(CombatState)
                        && e.CardPlay.Card.Owner == Owner
                        && e.CardPlay.IsFirstInSeries
                        && e.CardPlay.Card.Type == CardType.Attack
                        && e.CardPlay.Resources.EnergySpent < cost)
            .Select(e => e.CardPlay.Card)
            .ToList();

        foreach (var original in attacks)
        {
            if (CombatState is null || Owner.Creature.IsDead) return;
            var copy = CombatState.CreateCard(original.CanonicalInstance, Owner);
            if (original.IsUpgraded && copy.IsUpgradable) CardCmd.Upgrade(copy);
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
            if (copy.Pile?.Type != PileType.Hand) continue;
            copy.ExhaustOnNextPlay = true;
            await CardCmd.AutoPlay(choiceContext, copy, null);
        }
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}
