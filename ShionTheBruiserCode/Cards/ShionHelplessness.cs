using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Learned Lesson's curse. 2 cost. When you play an Attack or gain a buff, this card gains 1 charge instead: the Attack is
/// played (and paid for) but does nothing (<see cref="PurpleParryPatch"/>), and the buff isn't gained. The Chaos Emeralds' passives still work, and what they give isn't cancelled.
/// At 5 charges, transforms into Awakening. Exhaust. Retain.
/// </summary>
[Pool(typeof(CurseCardPool))]
public class ShionHelplessness() : ShionChargeCard(2, CardType.Curse, CardRarity.Curse, TargetType.None)
{
    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(ChargesVar, 0),
        new DynamicVar(GainVar, 1),
        new DynamicVar(GoalVar, 5),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<ShionAwakening>()];

    protected override CardModel NextCard => ModelDb.Card<ShionAwakening>();

    /// <summary>The one in the player's Hand that cancels this Attack. Null when it resolves normally.</summary>
    public static ShionHelplessness? Cancelling(CardModel card) =>
        card.Type == CardType.Attack && card.Owner.PlayerCombatState != null
            ? PileType.Hand.GetPile(card.Owner).Cards.OfType<ShionHelplessness>().FirstOrDefault(c => c != card)
            : null;

    /// <summary>Instead of the Attack's effect. A replay is cancelled too, without another charge.</summary>
    public Task AbsorbAttack(CardPlay cardPlay) => cardPlay.IsFirstInSeries ? GainCharge() : Task.CompletedTask;

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner.Creature || !IsInHand || !IsBuffGain(canonicalPower, amount)) return false;
        if (target.Powers.OfType<EmeraldPassive>().Any(passive => passive.IsGiving(canonicalPower))) return false;
        modifiedAmount = 0m;
        return true;
    }

    public override Task AfterModifyingPowerAmountReceived(PowerModel power) => GainCharge();
}
