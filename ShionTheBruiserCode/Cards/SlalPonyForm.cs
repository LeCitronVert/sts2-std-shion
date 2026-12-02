using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Event card (Welcome to Ponyville). Add Novel to ALL your cards.
/// The first time you play a Novel card each turn, add a Fresh Idea into your Hand. 2 (1)-cost.
/// </summary>
public class SlalPonyForm() : SlalTheEndlessCard(2,
    CardType.Power, CardRarity.Event,
    TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [SlalCardTags.Form];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Novel),
        HoverTipFactory.FromCard<SlalFreshIdea>(),
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;
        await SlalMechanicsHelper.EnsureCreatureHasNovelTracker(card.Owner.Creature);
        foreach (var other in ShionMechanicsHelper.GetAllCombatCards(card.Owner).ToList())
        {
            SlalMechanicsHelper.AddNovel(other);
        }

        await PowerCmd.Apply<PonyForm>(choiceContext, card.Owner.Creature, 1, card.Owner.Creature, card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
