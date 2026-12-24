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
/// Overheating 1. 0 Stars. Request 2 and 4 (1, 2 and 4). Choose 1 card in your Draw Pile to put into your Hand.
/// </summary>
public class FryGratuitousEnglish() : FryOverheatingCard(0,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override int BaseOverheating => 1;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.Request];

    protected override IEnumerable<DynamicVar> CardVars => [new CardsVar(1)];

    private int[] Requests => IsUpgraded ? [1, 2, 4] : [2, 4];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await FryMechanicsHelper.Request(choiceContext, this, Requests, RequestPreview.Of(RequestKind.Support, RequestEntry.Draw(RequestEntry.Fixed(DynamicVars.Cards.BaseValue))), async ctx =>
        {
            var cards = await CardSelectCmd.FromCombatPile(
                ctx,
                PileType.Draw.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue)
            );
            await CardPileCmd.Add(cards, PileType.Hand);
        });
    }

    protected override void OnUpgrade()
    {
    }
}
