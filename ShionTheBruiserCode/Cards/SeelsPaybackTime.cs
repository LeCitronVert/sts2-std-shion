using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team Blast. Blood Bend X. Deal damage equal to the missing HP of ALL other players (ALL players) X times.
/// </summary>
public class SeelsPaybackTime() : SeelsTheRecklessCard(0,
    CardType.Attack, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DreamersKeywords.TeamBlast];

    protected override HashSet<CardTag> CanonicalTags => [SeelsCardTags.Blood];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => PreviewMissingHp(card)),
        new CalculationExtraVar(1),
        new CalculatedVar("HitAmount").WithMultiplier((card, _) => SeelsMechanicsHelper.PreviewBloodBendX(card)),
    ];

    private static int GetMissingHp(CardModel card) =>
        card.CombatState!.GetTeammatesOf(card.Owner.Creature)
            .Where(c => c.IsPlayer && (card.IsUpgraded || c != card.Owner.Creature))
            .Sum(c => c.MaxHp - c.CurrentHp);

    /// <summary>
    /// Preview only: the Blood Bend heals you first, which matters when you count yourself (upgraded).
    /// </summary>
    private static int PreviewMissingHp(CardModel card)
    {
        var missing = GetMissingHp(card);
        if (!card.IsUpgraded) return missing;
        var self = card.Owner.Creature;
        return missing - Math.Min(SeelsMechanicsHelper.PreviewBloodBendX(card), self.MaxHp - self.CurrentHp);
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SeelsCardKeywords.BloodBend),
        HoverTipFactory.FromPower<Blood>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (CombatState is null) return;

        var x = await SeelsMechanicsHelper.BloodBend(choiceContext, this);
        var damage = GetMissingHp(this);

        var hits = UntelegraphAttacks.ActualHits(this, x);
        if (hits > 0 && damage > 0)
        {
            await DamageCmd.Attack(damage)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithHitCount(hits)
                .WithHitFx("vfx/vfx_bloody_impact")
                .Execute(choiceContext);
        }

        await DreamersMechanicsHelper.ExhaustAllTeamBlasts(choiceContext, play);
    }

    protected override void OnUpgrade()
    {
    }
}
