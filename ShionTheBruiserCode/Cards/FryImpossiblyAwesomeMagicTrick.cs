using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Costs 0 and 5 Stars. Spell - Overheating 5. Exhaust a card in your Hand. Request 3: add 2 (3) copies of that card on top of your
/// Draw Pile. Nothing is Requested without a card to Exhaust.
/// </summary>
public class FryImpossiblyAwesomeMagicTrick() : FrySpellCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    public override int CanonicalStarCost => 5;

    protected override int BaseOverheating => 5;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.Request];

    protected override IEnumerable<DynamicVar> CardVars => [
        new DynamicVar("Request", 3M),
        new CardsVar(2),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var chosen = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1),
            c => c != this,
            this
        )).FirstOrDefault();
        if (chosen is null) return;

        await CardCmd.Exhaust(choiceContext, chosen);

        var owner = Owner;
        var copies = DynamicVars.Cards.IntValue;
        await FryMechanicsHelper.Request(choiceContext, this, DynamicVars["Request"].IntValue,
            RequestPreview.Of(RequestKind.Support, RequestEntry.Card(RequestEntry.Fixed(copies))), async _ =>
            {
                var results = new List<CardPileAddResult>();
                for (var i = 0; i < copies; i++)
                {
                    results.Add(await CardPileCmd.AddGeneratedCardToCombat(chosen.CreateClone(), PileType.Draw, owner, CardPilePosition.Top));
                }
                CardCmd.PreviewCardPileAdd(results);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
