using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Mana X: this card has Retain. When played, its Star cost increases by X and it returns to your Hand.
/// At the end of your turn, the Star cost goes down by 1 (never below the printed cost).
/// Played without enough Stars, it's discarded instead and you gain 1 Star (see <see cref="ManaMechanic"/>).
/// </summary>
public abstract class FryManaCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    FryTheCommanderCard(cost, type, rarity, target)
{
    public const string ManaKey = "Mana";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, FryCardKeywords.Mana, ..ExtraKeywords];

    protected virtual IEnumerable<CardKeyword> ExtraKeywords => [];

    protected abstract int BaseMana { get; }

    protected abstract IEnumerable<DynamicVar> ManaCardVars { get; }

    protected sealed override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(ManaKey, BaseMana),
        ..ManaCardVars,
    ];

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (await ManaMechanic.TryFizzle(this, play)) return;

        await OnManaCardPlay(choiceContext, play);
        ManaMechanic.AddCost(this, DynamicVars[ManaKey].IntValue);
    }

    protected abstract Task OnManaCardPlay(PlayerChoiceContext choiceContext, CardPlay play);

    // The result pile is decided before OnPlay (the fizzle flag is set while spending resources, before that):
    // a fizzled play is discarded, otherwise the card returns to the Hand.
    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location)
    {
        if (card != this || location.pileType != PileType.Discard) return location;
        return location with { pileType = ManaMechanic.IsFizzling(this) ? PileType.Discard : PileType.Hand };
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature)) ManaMechanic.Decay(this);
        return Task.CompletedTask;
    }
}
