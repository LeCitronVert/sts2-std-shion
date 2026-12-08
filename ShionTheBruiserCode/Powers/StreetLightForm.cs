using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// The first X Fresh Ideas you play each turn grant 1 energy.
/// </summary>
public class StreetLightForm : SlalFirstPlaysEachTurnPower
{
    public const int EnergyAmount = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<SlalFreshIdea>(),
        HoverTipFactory.ForEnergy(this),
    ];

    /// <summary>Whether the next Fresh Idea played this turn would still grant energy (Fresh Idea's preview).</summary>
    public bool HasChargeLeft => DisplayAmount > 0;

    protected override bool ShouldTrigger(CardPlay cardPlay) => cardPlay.Card is SlalFreshIdea;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, CardPlay cardPlay, Player player)
    {
        await PlayerCmd.GainEnergy(EnergyAmount, player);
    }
}
