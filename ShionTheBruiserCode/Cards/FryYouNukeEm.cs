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
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// X Stars. Deal 10 (15) damage to ALL enemies. Increase this damage by 10 (15) per X. Lose X Max HP. Exhaust.
/// </summary>
public class FryYouNukeEm() : FryTheCommanderCard(0,
    CardType.Attack, CardRarity.Rare,
    TargetType.AllEnemies)
{
    public override bool HasStarCostX => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(10M, ValueProp.Move),
        new DynamicVar("PerX", 10M),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is null) return;
        var x = ResolveStarXValue();
        var damage = DynamicVars.Damage.BaseValue + DynamicVars["PerX"].BaseValue * x;
        await DamageCmd.Attack(damage)
            .FromCard(this, play)
            .TargetingAllOpponents(CombatState)
            .BeforeDamage(() => VanillaVfx.FireSmokePuffs(CombatState.HittableEnemies.ToList()))
            .Execute(choiceContext);
        if (x > 0)
        {
            await Sts2Compat.LoseMaxHp(choiceContext, Owner.Creature, x, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5M);
        DynamicVars["PerX"].UpgradeValueBy(5M);
    }
}
