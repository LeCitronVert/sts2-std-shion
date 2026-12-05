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
/// Mana 1. Deal 8 damage to a random enemy 2 times. For this combat, increase this card's number of hits by 1 and
/// reduce its cost by 1 energy.
/// </summary>
public class FryMagicMissileStorm() : FryManaCard(1,
    CardType.Attack, CardRarity.Rare,
    TargetType.RandomEnemy)
{
    public override int CanonicalStarCost => 1;

    protected override int BaseMana => 1;

    protected override IEnumerable<DynamicVar> ManaCardVars => [
        new DamageVar(8M, ValueProp.Move),
        new RepeatVar(2),
    ];

    protected override async Task OnManaCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is null) return;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        // One multi-hit attack (a new random target per hit) so Vigor and the like apply to every hit
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingRandomOpponents(CombatState)
            .WithHitCount(DynamicVars.Repeat.IntValue)
            .WithNoAttackerAnim()
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        // Combat-only: combat cards are clones of the deck cards
        DynamicVars.Repeat.BaseValue += 1;
        if (EnergyCost.GetWithModifiers(CostModifiers.None) > 0) EnergyCost.AddThisCombat(-1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3M); //todo : upgrade not specified
    }
}
