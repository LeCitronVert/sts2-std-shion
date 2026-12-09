using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (anyone): you and your partner draw 1 (2) card(s) and reduce their Energy and Star cost by 1 this combat. Exhaust.
/// Only the cards this draws are reduced; X costs are left alone.
/// </summary>
public class ShionSteadfastAlly() : ShionTeamUpCard(0,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel? PartnerCharacter => null;

    protected override IEnumerable<CardKeyword> TeamUpKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(1),
        new DynamicVar("CostReduction", 1),
    ];

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var reduction = DynamicVars["CostReduction"].IntValue;
        foreach (var player in new[] { initiator, partner })
        {
            var drawn = (await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, player)).ToList();
            foreach (var card in drawn)
            {
                if (!card.EnergyCost.CostsX)
                {
                    card.EnergyCost.AddThisCombat(-reduction, reduceOnly: true);
                }

                var stars = card.GetStarCostThisCombat();
                if (!card.HasStarCostX && stars > 0)
                {
                    card.SetStarCostThisCombat(Math.Max(0, stars - reduction));
                }
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
