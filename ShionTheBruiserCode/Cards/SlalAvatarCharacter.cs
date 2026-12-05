using ShionTheBruiser.ShionTheBruiserCode.Variables;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// TD Fact: Always Novel. Confuse. Apply additional Confusion equal to the number of Novel cards you played this combat
/// (this one not counted). Costs 2 (1).
/// (The class keeps its old name so existing saves still find it.)
/// </summary>
public class SlalAvatarCharacter() : SlalTheEndlessCard(2,
    CardType.Skill, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [SlalCardKeywords.AlwaysNovel, SlalCardKeywords.Confuse];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new HasTargetVar(),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("ConfuseAmount").WithMultiplier((card, target) => SlalMechanicsHelper.ConfusePreview(card, target)),
        new CalculatedVar("NovelAmount").WithMultiplier((card, target) =>
            PreviewHelper.ModifiedConfusion(card, NovelCardsPlayed(card), target)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Confusion>(),
        HoverTipFactory.FromKeyword(SlalCardKeywords.Novel),
    ];

    private static int NovelCardsPlayed(CardModel card) => card.Owner.Creature.GetPower<NovelTracker>()?.NovelCardsPlayed ?? 0;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        // Read before this card's own Novel play is counted
        var extra = NovelCardsPlayed(this);
        await SlalMechanicsHelper.Confuse(choiceContext, this, play.Target);
        if (extra > 0 && play.Target.IsAlive)
        {
            await PowerCmd.Apply<Confusion>(choiceContext, play.Target, extra, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
