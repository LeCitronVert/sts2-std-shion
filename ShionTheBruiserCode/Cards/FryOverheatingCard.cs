using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Overheating X: each play adds X to this card's Star cost (see <see cref="SpellMechanic"/>). Costs 0 Stars unless told otherwise.
/// </summary>
public abstract class FryOverheatingCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    FryTheCommanderCard(cost, type, rarity, target)
{
    public const string OverheatingKey = "Overheating";

    public override int CanonicalStarCost => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [FryCardKeywords.Overheating, ..ExtraKeywords];

    protected virtual IEnumerable<CardKeyword> ExtraKeywords => [];

    protected abstract int BaseOverheating { get; }

    protected virtual IEnumerable<DynamicVar> CardVars => [];

    protected sealed override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(OverheatingKey, BaseOverheating),
        ..CardVars,
    ];

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // Only a Spell can fizzle
        if (await SpellMechanic.TryFizzle(this, play)) return;

        await OnCardPlay(choiceContext, play);
        await SpellMechanic.IncreaseCost(choiceContext, this, DynamicVars[OverheatingKey].IntValue);
    }

    /// <summary>The card's own effect. Its Star cost goes up after it.</summary>
    protected abstract Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play);
}
