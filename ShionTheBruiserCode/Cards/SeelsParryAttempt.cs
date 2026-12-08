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
/// Gain 6 (7) Block, plus 4 (5) times this card's energy cost. If that cost is 2 or more, gain 2 Blur.
/// </summary>
public class SeelsParryAttempt() : SeelsTheRecklessCard(1,
    CardType.Skill, CardRarity.Common,
    TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("BlockBase", 6M),
        new DynamicVar("BlockPerEnergy", 4M),
        // Base/Extra stay 0/1 so they can be shared with BlurAmount; the real formula lives in the multiplier.
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) =>
            card.DynamicVars["BlockBase"].BaseValue + card.DynamicVars["BlockPerEnergy"].BaseValue * card.EnergyCost.GetResolved()),
        new CalculatedVar("BlurAmount").WithMultiplier((card, _) => BlurFor(card.EnergyCost.GetResolved())),
        new DynamicVar("BlurMinCost", BlurMinCost),
        new DynamicVar("Blur", BlurGain),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<BlurPower>(),
        HoverTipFactory.FromKeyword(SeelsCardKeywords.Erratic),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var cost = EnergyCost.GetResolved();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.CalculatedBlock.Calculate(play.Target), DynamicVars.CalculatedBlock.Props, play);
        var blur = BlurFor(cost);
        if (blur > 0)
        {
            await PowerCmd.Apply<BlurPower>(choiceContext, Owner.Creature, blur, Owner.Creature, this);
        }
    }

    public const int BlurMinCost = 2;
    public const int BlurGain = 2;

    private static int BlurFor(int cost) => cost >= BlurMinCost ? BlurGain : 0;

    protected override void OnUpgrade()
    {
        DynamicVars["BlockBase"].UpgradeValueBy(1M);
        DynamicVars["BlockPerEnergy"].UpgradeValueBy(1M);
    }
}
