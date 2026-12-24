using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Enums;

public static class FryCardKeywords
{
    // Hover tip only keywords: their amount is written in the card text.
    /// <summary>Spell: Retain, returns to the Hand. Too expensive in Stars: free, discarded, costs 1 less until played.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Spell;

    /// <summary>Overheating X: each play adds X to the card's Star cost.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Overheating;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Request;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Refuse;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Valkyrs;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Argue;

    /// <summary>Hurry up: reduce ALL your Requested counters by 1.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword HurryUp;

    /// <summary>Cool Down X: reduce the Star cost of ALL cards in your Hand by X until played.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword CoolDown;

    /// <summary>Valkyr Strike: the Valkyrs deal 6 damage to ALL enemies, increased by Recon.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword ValkyrStrike;

    /// <summary>Valkyr Block: the Valkyrs grant 5 Block, increased by Recon.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword ValkyrBlock;
}
