using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Gain 1 Flashback. Confuse 3 (4) times. Apply 5 (7) Weak.
/// No damage since 2026-12-17.
/// </summary>
public class SlalAnvilGag() : SlalTheEndlessCard(1,
    CardType.Skill, CardRarity.Ancient,
    TargetType.AnyEnemy)
{
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<Flashback>(1),
        new RepeatVar(3),
        new PowerVar<WeakPower>(5),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        // The Flashback gained first counts toward the Confusion
        new CalculatedVar("ConfuseAmount").WithMultiplier((card, target) =>
            SlalMechanicsHelper.ConfusePreview(card, target, card.DynamicVars["Flashback"].IntValue)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Flashback>(),
        HoverTipFactory.FromKeyword(SlalCardKeywords.Confuse),
        HoverTipFactory.FromPower<Confusion>(),
        HoverTipFactory.FromPower<WeakPower>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);

        await SlalMechanicsHelper.GainFlashback(choiceContext, Owner.Creature, DynamicVars["Flashback"].BaseValue, this);

        // An anvil falls on the target's head; the effects land when it does
        if (SlalVfx.PlayFallingGag(play.Target, SlalVfx.Gag.Anvil))
        {
            await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", 0f);
            await Cmd.Wait(SlalVfx.GagFallTime);
        }

        for (var i = 0; i < DynamicVars.Repeat.IntValue && play.Target.IsAlive; i++)
        {
            await SlalMechanicsHelper.Confuse(choiceContext, this, play.Target);
        }

        if (play.Target.IsAlive)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, play.Target, DynamicVars.Weak.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Repeat.UpgradeValueBy(1);
        DynamicVars.Weak.UpgradeValueBy(2);
    }
}
