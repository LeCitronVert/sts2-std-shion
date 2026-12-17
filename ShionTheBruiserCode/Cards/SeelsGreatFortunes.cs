using MegaCrit.Sts2.Core.Entities.Players;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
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
/// Curse, 9 cost. Innate. Sly. If this is the only card in your Hand, play it. If transformed or exhausted, gain 88 gold.
/// Exhaust. Retain. (Since 2026-12-17: no longer Unplayable nor Eternal, and played as soon as it's alone.)
/// Playing it does nothing but Exhaust it, which gives the gold. It plays itself for free (<see cref="TryPlayAlone"/>, from
/// Patches/GreatFortunesAlonePatch.cs). The transform half is in Patches/GreatFortunesTransformPatch.cs.
/// In the curse pool for the curse frame, but never rolled by random curse effects.
/// </summary>
[Pool(typeof(CurseCardPool))]
public class SeelsGreatFortunes() : CustomCardModel(9, CardType.Curse, CardRarity.Curse, TargetType.None)
{
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath("seels");
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("seels");
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("seels");

    public const int GoldAmount = 88;

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedByModifiers => false;
    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [
        CardKeyword.Innate,
        CardKeyword.Sly,
        CardKeyword.Exhaust,
        CardKeyword.Retain,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(GoldAmount)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Transform)];

    /// <summary>Plays the player's Great Fortunes if it's the only card in their Hand (nothing while a card is still resolving).</summary>
    public static async Task TryPlayAlone(PlayerChoiceContext choiceContext, Player player)
    {
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead) return;
        if (CombatManager.Instance.IsExecutingCardOrPotionEffect(player)) return;
        if (PileType.Hand.GetPile(player).Cards is not [SeelsGreatFortunes alone]) return;
        await CardCmd.AutoPlay(choiceContext, alone, null);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card != this) return;
        await PlayerCmd.GainGold(DynamicVars.Gold.BaseValue, Owner);
    }
}
