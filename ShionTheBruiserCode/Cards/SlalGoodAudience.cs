using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (anyone): your partner gains Vigor equal to your Random. Costs 1 (0).
/// </summary>
public class SlalGoodAudience() : SlalTeamUpCard(1,
    CardType.Skill,
    TargetType.Self, CardRarity.Uncommon)
{
    public override CharacterModel? PartnerCharacter => null;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("VigorAmount").WithMultiplier((card, _) =>
            card.CombatState is null ? 0 : SlalMechanicsHelper.GetRandom(((SlalGoodAudience)card).Slal)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Powers.Random>(),
        HoverTipFactory.FromPower<VigorPower>(),
    ];

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var random = SlalMechanicsHelper.GetRandom(initiator.Creature);
        if (random > 0) await PowerCmd.Apply<VigorPower>(choiceContext, partner.Creature, random, initiator.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
