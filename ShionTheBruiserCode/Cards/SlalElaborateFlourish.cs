using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Variables;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Confuse (upgraded: Confuse twice). If you are Weak, Confuse again. If the target is Weak, Confuse again.
/// </summary>
public class SlalElaborateFlourish() : SlalTheEndlessCard(1,
    CardType.Skill, CardRarity.Common,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new HasTargetVar(),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("ConfuseAmount").WithMultiplier((card, target) =>
            target is null ? 0 : SlalMechanicsHelper.ConfusePreview(card, target) * TimesApplied(card, target)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Confuse),
        HoverTipFactory.FromPower<Confusion>(),
        HoverTipFactory.FromPower<WeakPower>(),
    ];

    protected override bool ShouldGlowGoldInternal => CombatState != null && Owner.Creature.HasPower<WeakPower>();

    private static int TimesApplied(CardModel card, Creature target)
    {
        var times = card.IsUpgraded ? 2 : 1;
        if (card.Owner.Creature.HasPower<WeakPower>()) times++;
        if (target.HasPower<WeakPower>()) times++;
        return times;
    }

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;
        ArgumentNullException.ThrowIfNull(play.Target);

        // Slal whirls on herself (visual only)
        if (SlalVfx.PlayWhirl(card.Owner.Creature))
        {
            await Cmd.Wait(SlalVfx.WhirlTime * 0.6f);
        }

        var times = TimesApplied(card, play.Target);
        for (var i = 0; i < times && play.Target.IsAlive; i++)
        {
            await SlalMechanicsHelper.Confuse(choiceContext, card, play.Target);
        }
    }

    protected override void OnUpgrade()
    {

    }
}
