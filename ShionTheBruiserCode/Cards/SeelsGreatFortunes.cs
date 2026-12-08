using MegaCrit.Sts2.Core.Entities.Players;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Seels' curse, only obtained from The Gambler event.
/// Curse. Innate. Sly. If this card is transformed, exhausted, or the only one in your Hand at the end of your turn,
/// gain 88 gold. Exhaust. Retain. Eternal. (Alone in Hand at end of turn: it Exhausts itself, which gives the gold.)
/// Unplayable like every curse: Sly still auto-plays it when discarded, which Exhausts it (gold).
/// The transform half is in Patches/GreatFortunesTransformPatch.cs (Eternal only allows it in combat).
/// In the curse pool for the curse frame, but never rolled by random curse effects.
/// </summary>
[Pool(typeof(CurseCardPool))]
public class SeelsGreatFortunes() : CustomCardModel(-1, CardType.Curse, CardRarity.Curse, TargetType.None)
{
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath("seels");
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("seels");
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("seels");

    public const int GoldAmount = 88;

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedByModifiers => false;
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [
        CardKeyword.Unplayable,
        CardKeyword.Innate,
        CardKeyword.Sly,
        CardKeyword.Exhaust,
        CardKeyword.Retain,
        CardKeyword.Eternal,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(GoldAmount)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Transform)];

    // BeforeFlush runs at end of turn while the Hand is still intact (see Gambling Addiction)
    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || CombatState is null || Pile?.Type != PileType.Hand) return;
        if (PileType.Hand.GetPile(Owner).Cards.Count != 1) return;
        await CardCmd.Exhaust(choiceContext, this);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card != this) return;
        await PlayerCmd.GainGold(DynamicVars.Gold.BaseValue, Owner);
    }
}
