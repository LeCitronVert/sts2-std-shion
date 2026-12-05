using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Variables;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Slimy. Gain 10 Block. Double (triple) both your Weak and the enemy's Weak. Exhaust.
/// </summary>
public class SlalSlimeHug(): SlalSlimyCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    public const int NormalMultiplier = 2;
    public const int UpgradedMultiplier = 3;

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10M, ValueProp.Move)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [SlalCardKeywords.Slimy, CardKeyword.Exhaust];

    private int Multiplier => IsUpgraded ? UpgradedMultiplier : NormalMultiplier;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var creature = Owner.Creature;
        ArgumentNullException.ThrowIfNull(play.Target);

        // Gunk Up's goop, visual only
        var goop = NGoopyImpactVfx.Create(play.Target);
        if (goop != null) NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(goop);

        await CreatureCmd.GainBlock(creature, DynamicVars.Block, play);

        // Multiplying Weak = gaining (multiplier - 1) times what's there
        foreach (var holder in new[] { creature, play.Target })
        {
            var weak = holder.GetPowerAmount<WeakPower>();
            if (weak <= 0 || !holder.IsAlive) continue;
            await PowerCmd.Apply<WeakPower>(choiceContext, holder, weak * (Multiplier - 1), creature, this);
        }
    }

    protected override void OnUpgrade()
    {
    }
}
