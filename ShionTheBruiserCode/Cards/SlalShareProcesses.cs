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
/// Team-Up (Defect): gain Memory equal to your partner's Focus. Your partner gains Focus equal to your Memory. Costs 2 (1).
/// Both amounts are read first, so neither gain feeds the other.
/// </summary>
public class SlalShareProcesses() : SlalTeamUpCard(2,
    CardType.Power,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Defect>();

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("MemoryAmount").WithMultiplier((card, _) => ((SlalShareProcesses)card).PreviewMemory()),
        new CalculatedVar("FocusAmount").WithMultiplier((card, _) =>
            card.CombatState is null ? 0 : SlalMechanicsHelper.GetMemory(((SlalShareProcesses)card).Slal)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Memory>(),
        HoverTipFactory.FromPower<FocusPower>(),
    ];

    private static int FocusOf(Player player) => Math.Max(player.Creature.GetPowerAmount<FocusPower>(), 0);

    /// <summary>Preview only. On Slal's card, the first Defect who can be the Partner.</summary>
    private int PreviewMemory()
    {
        if (CombatState is null) return 0;
        var partner = IsPartnerCopy ? Owner : TeamUpHelper.GetPartners(this, Owner).FirstOrDefault();
        return partner is null ? 0 : FocusOf(partner);
    }

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var focus = FocusOf(partner);
        var memory = SlalMechanicsHelper.GetMemory(initiator.Creature);

        await SlalMechanicsHelper.GainMemory(choiceContext, initiator.Creature, focus, this);
        if (memory > 0) await PowerCmd.Apply<FocusPower>(choiceContext, partner.Creature, memory, initiator.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
