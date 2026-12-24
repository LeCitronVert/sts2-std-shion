using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Upgraded Fry starter relic. Whenever you end your turn, gain Stars equal to your unspent energy, then Cool Down 1.
/// </summary>
public class PristineCape : BattlewornCape
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("CoolDown", 1M)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.CoolDown)];

    // Before the Hand is discarded: Retained cards keep the discount
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        await base.BeforeSideTurnEnd(choiceContext, side, participants);
        if (!participants.Contains(Owner.Creature)) return;
        await FryMechanicsHelper.CoolDown(Owner, DynamicVars["CoolDown"].IntValue);
    }

    public override RelicModel? GetUpgradeReplacement() => null;
}
