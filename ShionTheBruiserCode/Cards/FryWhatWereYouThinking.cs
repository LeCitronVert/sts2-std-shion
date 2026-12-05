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
/// Lose 4 HP. Gain Recon equal to the HP you lost this combat. Hurry up. Exhaust (upgraded: no Exhaust).
/// </summary>
public class FryWhatWereYouThinking() : FryTheCommanderCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, FryCardKeywords.HurryUp];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new HpLossVar(4),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        // Including the HP this card makes you lose (preview: assumes all of it is lost)
        new CalculatedVar("ReconAmount").WithMultiplier((card, _) =>
            FryComebackMechanic.HpLostThisCombat(card.Owner.Creature) + Math.Min(card.DynamicVars.HpLoss.IntValue, card.Owner.Creature.CurrentHp)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<Recon>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var creature = Owner.Creature;
        await CreatureCmd.Damage(choiceContext, creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, play);
        if (creature.IsDead) return;
        await FryMechanicsHelper.GainRecon(choiceContext, creature, FryComebackMechanic.HpLostThisCombat(creature), this);
        await FryMechanicsHelper.HurryUp(choiceContext, creature);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}
