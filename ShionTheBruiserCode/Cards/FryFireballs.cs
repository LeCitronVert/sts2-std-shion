using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Spell - Overheating 1. Deal 8 (11) damage. Deal damage equal to this card's Star cost to ALL enemies.
/// </summary>
public class FryFireballs() : FrySpellCard(0,
    CardType.Attack, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override int CanonicalStarCost => 1;

    protected override int BaseOverheating => 1;

    protected override IEnumerable<DynamicVar> CardVars => [
        new DamageVar(8M, ValueProp.Move),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("StarDamage").WithMultiplier((card, _) => card.GetStarCostWithModifiers()),
    ];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (CombatState is null) return;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitVfxNode(t => NFireBurstVfx.Create(t, 0.75f))
            .Execute(choiceContext);

        // The Star cost this play paid (Overheating adds to it only after the play)
        var starDamage = Math.Max(GetStarCostWithModifiers(), 0);
        if (starDamage <= 0) return;
        foreach (var enemy in CombatState.HittableEnemies.ToList())
        {
            await DamageCmd.Attack(starDamage)
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitVfxNode(t => NFireBurstVfx.Create(t, 0.5f))
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3M); //todo : upgrade not specified
    }
}
