using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Add a Fresh Idea into your Hand. 1 (0)-cost.
/// </summary>
public class SlalSeeWhatSticks(): SlalSlimyCard(1,
    CardType.Skill, CardRarity.Basic,
    TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<SlalFreshIdea>(),
    ];
    
    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;

        if (card.CombatState is null) return;
         
        await CreatureCmd.TriggerAnim(card.Owner.Creature, "Cast", card.Owner.Character.CastAnimDelay);
        await CardPileCmd.AddGeneratedCardToCombat((CardModel) card.CombatState.CreateCard<SlalFreshIdea>(card.Owner), PileType.Hand, card.Owner);
    }

    // Upgrades into the old unupgraded version: 0-cost, still a plain Fresh Idea
    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
