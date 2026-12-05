using MegaCrit.Sts2.Core.Nodes.Vfx;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;
/// <summary>
/// Token. Deal 7 (8) damage. Deal 4 (5) additional damage for ALL of your cards with "Claw" in the name. Exhaust.
/// Counts every card you have in combat outside the Exhaust Pile (this one included), e.g. Claw Strike, Absurdly Sharp
/// Claws and the Defect's Claw.
/// </summary>
[Pool(typeof(TokenCardPool))]
public class FryClawStrike() : FryTheCommanderCard(1,
    CardType.Attack, CardRarity.Token,
    TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(7M, ValueProp.Move),
        new DynamicVar("Increase", 4M),
        new CalculationBaseVar(0),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
            card.DynamicVars.Damage.BaseValue + card.DynamicVars["Increase"].BaseValue * CountClawCards(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Claw>()];

    /// <summary>Your combat cards with "Claw" in their name, outside the Exhaust Pile.</summary>
    public static int CountClawCards(Player? player)
    {
        if (player is null) return 0;
        return SeelsMechanicsHelper.GetAllCombatCards(player)
            .Count(c => c.Pile?.Type != PileType.Exhaust && c.Title.Contains("Claw", StringComparison.OrdinalIgnoreCase));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitVfxNode(t => NScratchVfx.Create(t, goingRight: true))
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1M);
        DynamicVars["Increase"].UpgradeValueBy(1M);
    }
}
