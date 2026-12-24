using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Necrobinder): your partner's Osty gains Max HP equal to yours until you take unblocked attack damage. Costs 3 (2).
/// Nothing happens without a living Osty.
/// </summary>
public class SlalChaosGuardian() : SlalTeamUpCard(3,
    CardType.Power,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Necrobinder>();

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("MaxHpAmount").WithMultiplier((card, _) =>
            card.CombatState is null ? 0 : ((SlalChaosGuardian)card).Slal.MaxHp),
    ];

    protected override bool ShouldGlowRedInternal => IsPartnerCopy && Owner.IsOstyMissing;

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        if (partner.Osty is not { IsAlive: true } osty) return;

        var maxHp = initiator.Creature.MaxHp;
        await TeamUpPower.Apply<ChaosGuardian>(choiceContext, initiator.Creature, partner.Creature, maxHp, this);
        if (initiator.Creature.GetPower<ChaosGuardian>() is { } power) await power.Protect(osty, maxHp);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
