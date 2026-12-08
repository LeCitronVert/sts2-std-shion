using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Always Novel. Gain 6 Block. Gain 1 Dexterity for each Flashback. Lose ALL Flashbacks.
/// </summary>
public class SlalCartoonyDodge() : SlalTheEndlessCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.AllEnemies)
{
    public override bool GainsBlock => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [SlalCardKeywords.AlwaysNovel];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new BlockVar(6M, ValueProp.Move),
        new DynamicVar("DexterityPerFlashback", 1M),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("DexterityAmount").WithMultiplier((card, _) =>
            card.DynamicVars["DexterityPerFlashback"].BaseValue * SlalMechanicsHelper.GetFlashback(card.Owner.Creature)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<Flashback>(),
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;
        await CreatureCmd.GainBlock(card.Owner.Creature, card.DynamicVars.Block, play);

        var flashback = SlalMechanicsHelper.GetFlashback(card.Owner.Creature);
        if (flashback <= 0) return;
        await PowerCmd.Apply<DexterityPower>(choiceContext, card.Owner.Creature, card.DynamicVars["DexterityPerFlashback"].BaseValue * flashback, card.Owner.Creature, card);
        await SlalMechanicsHelper.LoseAllFlashback(card.Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        //todo : upgrade not specified
        EnergyCost.UpgradeBy(-1);
    }
}
