using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Enums;

public class SlalCardKeywords
{
    [CustomEnum, KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword Novel;

    /// <summary>Novel that isn't removed after being played.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword AlwaysNovel;
    
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Slimy;

    /// <summary>Fills your Hand with Slimed. Counts as Slimy.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword VerySlimy;

    // Hover tip only keywords: written in the card text.

    /// <summary>Add a random Goofball Token Power into your Hand.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Shapeshift;

    /// <summary>Shapeshift, with an upgraded Goofball Token Power.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword ShapeshiftPlus;

    /// <summary>Choose 1 of X random non-Rare cards from other characters to add into your Hand.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Mimic;

    /// <summary>Confuse: apply Confusion equal to your Random plus your Focus (at least 1).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Confuse;

    /// <summary>Lists the Goofball Token Powers.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword GoofballTokenPower;
}
