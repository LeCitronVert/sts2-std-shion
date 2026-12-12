using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Interesting keyword (since 2026-12-12): the first time you play that card each turn, the Architect's
/// <see cref="GrowingImpatience"/> doesn't count it. Emerald Powers and the cards that Chaos Emeralds create or modify
/// (Vines, Extra's Replay cards and copies, Water's copies, Avatar's chosen card) get it, only in his fight: it means
/// nothing elsewhere.
/// </summary>
public static class Interesting
{
    public static void Mark(CardModel card)
    {
        if (card.Keywords.Contains(DreamersKeywords.Interesting) || !StrifeArchitect.InArchitectFight(card.Owner)) return;
        card.AddKeyword(DreamersKeywords.Interesting);
    }
}
