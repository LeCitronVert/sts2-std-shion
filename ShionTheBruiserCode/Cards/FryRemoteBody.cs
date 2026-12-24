using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Defect), Fry: your partner gains Focus equal to your Recon this turn. Gain 1 Star for each different Orb
/// your partner has channeled (the Orbs in their slots). Costs 1 (0).
/// Until 2026-12-24 both players channeled a Shipping Orb (<see cref="Orbs.ShippingOrb"/>, no longer used).
/// </summary>
public class FryRemoteBody() : FryTeamUpCard(1,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Defect>();

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("FocusAmount").WithMultiplier((card, _) => ((FryRemoteBody)card).PreviewFocus()),
        new CalculatedVar("StarAmount").WithMultiplier((card, _) => ((FryRemoteBody)card).PreviewStars()),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Recon>(),
        HoverTipFactory.FromPower<FocusPower>(),
    ];

    private static int DifferentOrbs(Player player) =>
        player.PlayerCombatState?.OrbQueue.Orbs.Select(o => o.Id).Distinct().Count() ?? 0;

    private int PreviewFocus() => CombatState is null ? 0 : FryMechanicsHelper.GetRecon((Initiator ?? Owner).Creature);

    /// <summary>Preview only. On Fry's card, the first Defect who can be the Partner.</summary>
    private int PreviewStars()
    {
        if (CombatState is null) return 0;
        var partner = IsPartnerCopy ? Owner : TeamUpHelper.GetPartners(this, Owner).FirstOrDefault();
        return partner is null ? 0 : DifferentOrbs(partner);
    }

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var recon = FryMechanicsHelper.GetRecon(initiator.Creature);
        if (recon > 0)
        {
            await PowerCmd.Apply<RemoteBodyFocus>(choiceContext, partner.Creature, recon, initiator.Creature, this);
        }

        var stars = DifferentOrbs(partner);
        if (stars > 0) await PlayerCmd.GainStars(stars, initiator);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
