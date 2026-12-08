using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Can only be played if you have 9 or more Attacks in your Discard Pile. Deal 25 (30) damage 9 times.
/// Shows how many Attacks are in your Discard Pile in combat.
/// </summary>
public class FryInfinityPlusOneSword() : FryTheCommanderCard(0,
    CardType.Attack, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public const int RequiredAttacks = 9;

    public override int CanonicalStarCost => 9;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(25M, ValueProp.Move),
        new RepeatVar(9),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("AttacksInDiscard").WithMultiplier((card, _) => AttacksInDiscard(card)),
    ];

    private static int AttacksInDiscard(CardModel card) =>
        card.CombatState is null ? 0 : PileType.Discard.GetPile(card.Owner).Cards.Count(c => c.Type == CardType.Attack);

    protected override bool IsPlayable => AttacksInDiscard(this) >= RequiredAttacks;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitCount(DynamicVars.Repeat.IntValue)
            .WithHitFx(null, null, "heavy_attack.mp3")
            .WithHitVfxNode(t => NBigSlashVfx.Create(t))
            .WithHitVfxNode(t => NBigSlashImpactVfx.Create(t))
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5M);
    }
}
