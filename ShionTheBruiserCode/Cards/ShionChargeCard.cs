using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Learned Lesson's cards (Helplessness, Awakening, The Will to Fight, Super Kamehameha): each gains charges while it's in
/// its owner's Hand, whenever they play an Attack or gain a buff, and turns into the next one once it has enough. The next
/// one keeps the charges, and the upgrade.
/// </summary>
public abstract class ShionChargeCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    ShionTheBruiserCard(cost, type, rarity, target)
{
    protected const string ChargesVar = "Charges";
    protected const string GainVar = "ChargeGain";
    protected const string GoalVar = "ChargeGoal";

    public int Charges
    {
        get => DynamicVars[ChargesVar].IntValue;
        private set => DynamicVars[ChargesVar].BaseValue = value;
    }

    protected bool IsInHand => Pile?.Type == PileType.Hand;

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    /// <summary>The card it turns into (canonical). Null for the last one, which doesn't gain charges.</summary>
    protected virtual CardModel? NextCard => null;

    /// <summary>
    /// Whether that's a buff the player gains. Not the mechanics that are powers for the game only: the Act 4 fight's
    /// (Rings, Super Form, the emeralds' passives, the finale's) and Euden's Shapeshift and Overdrive, which would break.
    /// </summary>
    protected static bool IsBuffGain(PowerModel power, decimal amount) =>
        amount > 0m && power.IsVisible && power.GetTypeForAmount(amount) == PowerType.Buff
        && power is not (Rings or SuperFormPower or StrifeTodo1 or EmeraldPassive or EmeraldBurst or BerserkIndicator)
        && power.Id.Entry is not ("EUDENTHEPRINCE-SHAPESHIFTED_POWER" or "EUDENTHEPRINCE-OVERDRIVE_POWER");

    /// <summary>Real game path only.</summary>
    protected async Task GainCharge()
    {
        if (NextCard is not { } next || CombatState is not { } combat || !IsInHand) return;
        Charges += DynamicVars[GainVar].IntValue;
        if (Charges < DynamicVars[GoalVar].IntValue) return;

        var card = (ShionChargeCard)combat.CreateCard(next, Owner);
        if (IsUpgraded && card.IsUpgradable)
        {
            card.UpgradeInternal();
            card.FinalizeUpgradeInternal();
        }
        card.Charges = Charges;
        await CardCmd.Transform(this, card);
    }
}

/// <summary>The ones that gain charges without cancelling anything (<see cref="ShionAwakening"/>, <see cref="ShionTheWillToFight"/>).</summary>
public abstract class ShionChargingCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    ShionChargeCard(cost, type, rarity, target)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Replays are part of the same Attack
        if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack || !cardPlay.IsFirstInSeries) return;
        await GainCharge();
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        // A temporary power isn't a buff by itself: what it gives already counted
        if (power.Owner != Owner.Creature || power is ITemporaryPower || !IsBuffGain(power, amount)) return;
        await GainCharge();
    }

    protected override void OnUpgrade() => DynamicVars[GainVar].UpgradeValueBy(1m);
}
