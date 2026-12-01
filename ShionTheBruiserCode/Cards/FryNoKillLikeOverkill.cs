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
/// Deal 42 (52) damage. Then, if the enemy has less than 42 (52) HP (plus your Strength), deal 42 (52) damage again.
/// </summary>
public class FryNoKillLikeOverkill() : FryTheCommanderCard(0,
    CardType.Attack, CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    public override int CanonicalStarCost => 4;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(42M, ValueProp.Move),
        new ThresholdVar(42M),
    ];

    // The sheet: the HP threshold scales with Strength too
    private static decimal GetThreshold(CardModel card) =>
        card.DynamicVars[ThresholdVar.Key].BaseValue + card.Owner.Creature.GetPowerAmount<StrengthPower>();

    /// <summary>
    /// The HP threshold: its base value everywhere (card rewards, deck view...), plus the owner's Strength in combat. Shown
    /// green above the base value, red below it (negative Strength).
    /// </summary>
    private sealed class ThresholdVar(decimal baseValue) : DynamicVar(Key, baseValue)
    {
        public const string Key = "Threshold";

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            PreviewValue = card.CombatState != null && card.Owner?.Creature is { } creature
                ? BaseValue + creature.GetPowerAmount<StrengthPower>()
                : BaseValue;
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .Execute(choiceContext);

        if (!play.Target.IsAlive || play.Target.CurrentHp >= GetThreshold(this)) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(10M);
        DynamicVars[ThresholdVar.Key].UpgradeValueBy(10M);
    }
}
