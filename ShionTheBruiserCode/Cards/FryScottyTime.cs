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
/// Overheating 1. 0 Stars. Gain 1 (2) Recon. Hurry up. Cool Down 1.
/// </summary>
public class FryScottyTime() : FryOverheatingCard(2,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override int BaseOverheating => 1;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.HurryUp, FryCardKeywords.CoolDown];

    protected override IEnumerable<DynamicVar> CardVars => [
        new PowerVar<Recon>(1M),
        new DynamicVar("CoolDown", 1M),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<Recon>()];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await FryMechanicsHelper.GainRecon(choiceContext, Owner.Creature, DynamicVars["Recon"].BaseValue, this);
        await FryMechanicsHelper.HurryUp(choiceContext, Owner.Creature);
        await FryMechanicsHelper.CoolDown(Owner, DynamicVars["CoolDown"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Recon"].UpgradeValueBy(1M);
    }
}
