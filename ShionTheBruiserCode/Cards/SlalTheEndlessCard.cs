using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Base class for SlaI The Endless's cards.
/// Sets up image paths.
/// </summary>
[Pool(typeof(SlalTheEndlessCardPool))]
public abstract class SlalTheEndlessCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    // ── Image paths ──────────────────────────────────────────────────────────
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath("slal");
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("slal");
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath("slal");

    // Always Novel cards trigger through the Novel tracker, which the owner may not have yet (e.g. a Fresh Idea given to another character)
    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card != this || !Keywords.Contains(SlalCardKeywords.AlwaysNovel)) return;
        await SlalMechanicsHelper.EnsureCreatureHasNovelTracker(Owner.Creature);
    }
}

