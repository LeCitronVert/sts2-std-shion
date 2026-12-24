using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Spell (called Mana until 2026-12-24): Retain, returns to your Hand when played. All Spells have Overheating.
/// Played from the Hand without enough Stars, it's free but only lowers its Star cost by 1 until played, and is
/// discarded (see <see cref="SpellMechanic"/>).
/// </summary>
public abstract class FrySpellCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    FryOverheatingCard(cost, type, rarity, target)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, FryCardKeywords.Spell, ..base.CanonicalKeywords];

    // The result pile is decided before OnPlay (the fizzle flag is set while spending resources, before that):
    // a fizzled play is discarded (even a Spell that Exhausts), otherwise the card returns to the Hand.
    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location)
    {
        if (card != this) return location;
        if (SpellMechanic.IsFizzling(this)) return location with { pileType = PileType.Discard };
        return location.pileType == PileType.Discard ? location with { pileType = PileType.Hand } : location;
    }
}
