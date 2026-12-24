using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Character;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Fry): your partner deals damage equal to the Slimed in your Exhaust and Discard Piles, 3 times.
/// Gain 1 Dexterity. Costs 2 (1).
/// </summary>
public class SlalMetalSlime() : SlalTeamUpCard(2,
    CardType.Attack,
    TargetType.AnyEnemy)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<FryTheCommander>();

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
            card.CombatState is null ? 0 : CountSlimed(((SlalMetalSlime)card).Initiator ?? card.Owner)),
        new RepeatVar(3),
        new PowerVar<DexterityPower>(1),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Slimed>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    private static int CountSlimed(Player player) =>
        new[] { PileType.Exhaust, PileType.Discard }.Sum(p => p.GetPile(player).Cards.Count(c => c is Slimed));

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        ArgumentNullException.ThrowIfNull(play.Target);

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .WithHitCount(DynamicVars.Repeat.IntValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
        await PowerCmd.Apply<DexterityPower>(choiceContext, initiator.Creature, DynamicVars.Dexterity.BaseValue, initiator.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
