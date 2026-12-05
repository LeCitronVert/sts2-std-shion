using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// At the end of your turn, X is used as energy to play random non-Novel cards without Exhaust from your Discard Pile
/// (1+ cost only, see <see cref="SlalMechanicsHelper.PlayFromFlashback"/>), then this is removed.
/// Memory gives Flashback each turn, and the cards it plays apply more Confusion with Memory.
/// </summary>
public class Flashback : SlalTheEndlessPower
{
    // Shown by its own indicator instead of the buff row (SlalIndicators.cs); its hover tips stay.
    protected override bool IsVisibleInternal => false;

    /// <summary>The indicator's hover tip: this power's text with its current amount.</summary>
    public HoverTip CreateIndicatorHoverTip()
    {
        var description = SmartDescription;
        DynamicVars.AddTo(description);
        return new HoverTip(this, description.GetFormattedText(), true);
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Novel),
    ];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.Player is null) return;

        Flash();
        await SlalMechanicsHelper.PlayFromFlashback(choiceContext, Owner.Player, Amount);
    }

    // Removed after the turn ends rather than right after playing, so the cards it played can still read it
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }
}
