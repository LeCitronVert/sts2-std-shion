using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;
/// <summary>
/// Spell - Overheating 1. 0 Stars. Add 1 Claw Strike (Claw Strike+) into your Hand, and 1 into your Discard Pile for each Star this card costs.
/// </summary>
public class FryAbsurdlySharpClaws() : FrySpellCard(0,
    CardType.Skill, CardRarity.Common,
    TargetType.Self)
{
    protected override int BaseOverheating => 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<FryClawStrike>(IsUpgraded)];

    protected override IEnumerable<DynamicVar> CardVars => [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("DiscardClaws").WithMultiplier((card, _) => card.CombatState is null ? 0 : StarCost(card)),
    ];

    private static int StarCost(CardModel card) => Math.Max(card.GetStarCostWithModifiers(), 0);

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // The Star cost this play paid (Overheating adds to it only after the play)
        var piles = new[] { PileType.Hand }.Concat(Enumerable.Repeat(PileType.Discard, StarCost(this)));
        foreach (var pile in piles)
        {
            var claw = SlalMechanicsHelper.CreateCard<FryClawStrike>(Owner, upgraded: IsUpgraded);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardToCombat(claw, pile, Owner, CardPilePosition.Random));
        }
    }

    protected override void OnUpgrade()
    {
    }
}
