using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Spell - Overheating 1. Gain 6 (9) Block. Increase ALL your Requested counters by 1. Request a Valkyr Strike and a Valkyr Block in 1 turn.
/// </summary>
public class FryCapeSwish() : FrySpellCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    public override int CanonicalStarCost => 1;

    protected override int BaseOverheating => 1;

    public override bool GainsBlock => true;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.Request, FryCardKeywords.ValkyrStrike, FryCardKeywords.ValkyrBlock];

    protected override IEnumerable<DynamicVar> CardVars => [new BlockVar(6M, ValueProp.Move)];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        // The counters already there are pushed back; the two made by this card aren't
        await FryMechanicsHelper.IncreaseAllRequests(choiceContext, Owner.Creature, 1);
        await FryMechanicsHelper.RequestValkyrStrikes(choiceContext, this, [1]);
        await FryMechanicsHelper.RequestValkyrBlocks(choiceContext, this, [1]);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3M);
    }
}
