#if STS2_BETA
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Goo and Sap (Team-Up), on Slal: whenever you Mimic or Shapeshift, your Partner gains 1 Aim for each card discovered.
/// Whenever your Partner gains Stretch, gain as much Random (both times Amount).
/// </summary>
public class GooAndSap : TeamUpPower, ISlalDiscoveryListener
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<AimPower>(),
        HoverTipFactory.FromPower<StretchPower>(),
        HoverTipFactory.FromPower<Random>(),
    ];

    public async Task AfterCardsDiscovered(PlayerChoiceContext choiceContext, Player player, int count)
    {
        if (player.Creature != Owner) return;

        foreach (var partner in LivingPartners.ToList())
        {
            Flash();
            await PowerCmd.Apply<AimPower>(choiceContext, partner, count * Amount, Owner, null);
        }
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0 || Owner.IsDead || power is not StretchPower || !Partners.Contains(power.Owner)) return;

        Flash();
        await SlalMechanicsHelper.GainRandom(choiceContext, Owner, amount * Amount);
    }
}
#endif
