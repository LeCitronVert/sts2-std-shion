using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Patches;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using Random = ShionTheBruiser.ShionTheBruiserCode.Powers.Random;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Implemented by models that want to react to Slal's Random mechanic.
/// </summary>
public interface ISlalRandomListener
{
    /// <summary>Called whenever a creature gains Random.</summary>
    Task AfterRandomGained(PlayerChoiceContext choiceContext, Creature gainer, decimal amount) => Task.CompletedTask;

    /// <summary>Called each time a creature's Random reaches 10 (it gains 1 Memory).</summary>
    Task AfterRandomThresholdReached(PlayerChoiceContext choiceContext, Creature gainer) => Task.CompletedTask;
}

/// <summary>
/// Implement on a power (or any combat model) that reacts to Mimic and Shapeshift.
/// </summary>
public interface ISlalDiscoveryListener
{
    /// <summary>
    /// Called after a player Mimics or Shapeshifts, with the number of cards discovered: the cards shown by a Mimic
    /// (even if skipped), 1 for each Power created by a Shapeshift.
    /// </summary>
    Task AfterCardsDiscovered(PlayerChoiceContext choiceContext, Player player, int count) => Task.CompletedTask;
}

public static class SlalMechanicsHelper
{
    /// <summary>
    /// Novel or Always Novel.
    /// </summary>
    public static bool IsNovel(CardModel card)
    {
        return card.Keywords.Contains(SlalCardKeywords.Novel) || card.Keywords.Contains(SlalCardKeywords.AlwaysNovel);
    }

    /// <summary>
    /// Adds Novel to the card, unless it already is Always Novel.
    /// </summary>
    public static void AddNovel(CardModel card)
    {
        if (card.Keywords.Contains(SlalCardKeywords.AlwaysNovel)) return;
        card.AddKeyword(SlalCardKeywords.Novel);
    }

    /// <summary>
    /// Random gained from playing a Novel card.
    /// </summary>
    public const int NovelRandom = 1;

    /// <summary>
    /// Gains Random and removes Novel from ALL identical cards. Always Novel cards keep it.
    /// </summary>
    public static async Task TriggerNovel(PlayerChoiceContext choiceContext, CardModel card, Creature character)
    {
        if (!card.Keywords.Contains(SlalCardKeywords.AlwaysNovel))
        {
            card.RemoveKeyword(SlalCardKeywords.Novel);

            foreach (var copy in (character.Player?.PlayerCombatState?.AllCards ?? []).Where(c => c.Id == card.Id))
            {
                copy.RemoveKeyword(SlalCardKeywords.Novel);
            }
        }

        await PowerCmd.Apply<Random>(
            choiceContext,
            character,
            NovelRandom,
            character,
            null
        );
    }

    public static async Task EnsureCreatureHasNovelTracker(Creature creature)
    {
        if (!creature.HasPower<NovelTracker>())
        {
            await PowerCmd.Apply<NovelTracker>(
                new ThrowingPlayerChoiceContext(),
                creature,
                1,
                creature,
                null,
                true
            );
        }
    }

    public static CardModel? ChooseRandomCardWithoutNovelIfPossible(Player player, PileType pile)
    {
        var cardList = pile.GetPile(player);
        var cardWithoutNovelList = cardList.Cards.Where(c => !IsNovel(c)).ToList();

        return cardWithoutNovelList.Count > 0
            ? player.RunState.Rng.CombatCardSelection.NextItem(cardWithoutNovelList)
            : player.RunState.Rng.CombatCardSelection.NextItem(cardList.Cards)
        ;
    }

    // ── Random ──────────────────────────────────────────────────────────────

    /// <summary>
    /// The creature's current Random, as displayed on the power (1 to 10). 0 if it has none.
    /// </summary>
    public static int GetRandom(Creature creature)
    {
        return creature.GetPower<Random>()?.GetCurrentAmount() ?? 0;
    }

    /// <summary>
    /// Number of times the creature gained Random this combat.
    /// </summary>
    public static int GetTimesRandomGained(Creature creature)
    {
        return creature.GetPower<Random>()?.TimesGained ?? 0;
    }

    public static async Task GainRandom(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source = null)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<Random>(choiceContext, creature, amount, creature, source);
    }

    public static async Task TriggerRandomGained(PlayerChoiceContext choiceContext, Creature gainer, decimal amount)
    {
        if (gainer.CombatState is null) return;
        foreach (var listener in gainer.CombatState.IterateHookListeners().OfType<ISlalRandomListener>().ToList())
        {
            await listener.AfterRandomGained(choiceContext, gainer, amount);
        }
    }

    public static async Task TriggerRandomThresholdReached(PlayerChoiceContext choiceContext, Creature gainer)
    {
        if (gainer.CombatState is null) return;
        foreach (var listener in gainer.CombatState.IterateHookListeners().OfType<ISlalRandomListener>().ToList())
        {
            await listener.AfterRandomThresholdReached(choiceContext, gainer);
        }
    }

    // ── Memory / Flashback ──────────────────────────────────────────────────

    /// <summary>
    /// Gains Memory, plus as much Flashback right away (not written on the cards).
    /// </summary>
    public static async Task GainMemory(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source = null)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<Memory>(choiceContext, creature, amount, creature, source);
        await GainFlashback(choiceContext, creature, amount, source);
    }

    public static async Task GainFlashback(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source = null)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<Flashback>(choiceContext, creature, amount, creature, source);
    }

    /// <summary>
    /// Removes ALL the creature's Flashback.
    /// </summary>
    public static async Task LoseAllFlashback(Creature creature)
    {
        if (creature.GetPower<Flashback>() is { } flashback)
        {
            await PowerCmd.Remove(flashback);
        }
    }

    public static int GetFlashback(Creature creature)
    {
        return creature.GetPowerAmount<Flashback>();
    }

    /// <summary>
    /// Non-Novel playable cards without Exhaust, costing 1 or more energy (no X-cost or 0-cost cards).
    /// The energy cost must also fit in the Flashback left (see <see cref="PlayFromFlashback"/>).
    /// </summary>
    public static bool CanBePlayedByFlashback(Player player, CardModel card)
    {
        return !IsNovel(card)
            && !card.Keywords.Contains(CardKeyword.Unplayable)
            && !card.Keywords.Contains(CardKeyword.Exhaust)
            && !card.EnergyCost.CostsX
            && GetEnergyCost(card) >= 1;
    }

    /// <summary>
    /// Any playable card: Continuity Thread lets you pick it whatever it is.
    /// </summary>
    public static bool CanBePlayedByContinuityThread(CardModel card)
    {
        return !card.Keywords.Contains(CardKeyword.Unplayable);
    }

    /// <summary>
    /// Number of times the creature gained Flashback this combat (Memory's gains included).
    /// </summary>
    public static int GetTimesFlashbackGained(Creature creature)
    {
        if (creature.CombatState is null || !CombatManager.Instance.IsInProgress) return 0;
        return CombatManager.Instance.History.Entries
            .OfType<PowerReceivedEntry>()
            .Count(e => e.Actor == creature && e.Amount > 0 && e.Power is Flashback);
    }

    /// <summary>
    /// Cards Flashback is playing right now, with the extra Confusion they apply (the Memory amount).
    /// </summary>
    private static readonly Dictionary<CardModel, int> MemoryConfusionBonuses = [];

    /// <summary>
    /// Cards Flashback (or Continuity Thread) is playing right now.
    /// </summary>
    private static readonly HashSet<CardModel> CardsPlayedByFlashback = [];

    /// <summary>
    /// True while Flashback is playing this card (Plot Twist and Chaotic Clone then always Shapeshift).
    /// </summary>
    public static bool IsPlayedByFlashback(CardModel? card)
    {
        return card != null && CardsPlayedByFlashback.Contains(card);
    }

    /// <summary>
    /// The extra Confusion the card applies because Flashback is playing it with Memory (0 otherwise).
    /// </summary>
    public static int GetMemoryConfusionBonus(CardModel? card)
    {
        return card != null && MemoryConfusionBonuses.TryGetValue(card, out var bonus) ? bonus : 0;
    }

    public static int GetMemory(Creature creature)
    {
        return creature.GetPowerAmount<Memory>();
    }

    /// <summary>
    /// Flashback's end of turn: plays 1 random card from the Discard Pile costing X energy or less
    /// (see <see cref="CanBePlayedByFlashback"/>). Sarcophagus Form lets it play more cards (1 more per stack), but
    /// their total energy cost still can't go over X (each card is paid from what's left when it's picked).
    /// With Continuity Thread you instead choose 1 card per Flashback (any playable card), and they are Exhausted.
    /// Memory Blocked stops it this turn. Cards that apply Confusion apply as much more as the player's Memory.
    /// </summary>
    public static async Task PlayFromFlashback(PlayerChoiceContext choiceContext, Player player, int amount)
    {
        if (amount <= 0 || CombatManager.Instance.IsOverOrEnding) return;
        if (player.Creature.HasPower<MemoryBlocked>()) return;

        var confusionBonus = GetMemory(player.Creature);
        var continuityThread = player.Creature.GetPower<ContinuityThread>();
        if (continuityThread != null)
        {
            var chosen = await continuityThread.SelectCardsForFlashback(choiceContext, player, amount, CanBePlayedByContinuityThread);
            await MemoryAutoChoice.Run(player, () => AutoPlayFromDiscard(choiceContext, player, chosen, exhaust: true, confusionBonus: confusionBonus, fromFlashback: true));
            return;
        }

        await MemoryAutoChoice.Run(player, async () =>
        {
            var energyLeft = amount;
            var maxCards = 1 + player.Creature.GetPowerAmount<SarcophagusForm>();
            // A played card goes back to the Discard Pile: never pick it twice
            var played = new HashSet<CardModel>();
            while (energyLeft > 0 && played.Count < maxCards)
            {
                if (player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) break;
                var card = PickRandomCards(player, PileType.Discard, 1, c =>
                    !played.Contains(c) && CanBePlayedByFlashback(player, c) && GetEnergyCost(c) <= energyLeft).FirstOrDefault();
                if (card == null) break;

                // Paid at its cost when picked
                energyLeft -= GetEnergyCost(card);
                played.Add(card);
                await PlayOneFromDiscard(choiceContext, card, exhaust: false, confusionBonus, fromFlashback: true, played.Count - 1);
            }
        });
    }

    /// <summary>
    /// Raised for each card Flashback plays, with how many it played before it this proc (makes the Flashback bulbs hop).
    /// Visual only.
    /// </summary>
    public static event Action<Creature, int>? FlashbackCardPlayed;

    /// <summary>
    /// Plays the given cards from the Discard Pile, skipping those that left it in the meantime.
    /// </summary>
    public static async Task AutoPlayFromDiscard(PlayerChoiceContext choiceContext, Player player, IEnumerable<CardModel> cards, bool exhaust = false, int confusionBonus = 0, bool fromFlashback = false)
    {
        var played = 0;
        foreach (var card in cards.ToList())
        {
            if (player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) break;
            // A previous card may have moved it
            if (card.Pile?.Type != PileType.Discard) continue;

            await PlayOneFromDiscard(choiceContext, card, exhaust, confusionBonus, fromFlashback, played++);
        }
    }

    /// <summary>
    /// Plays one card from the Discard Pile. <paramref name="index"/>: how many cards this proc played before it.
    /// </summary>
    private static async Task PlayOneFromDiscard(PlayerChoiceContext choiceContext, CardModel card, bool exhaust, int confusionBonus, bool fromFlashback, int index)
    {
        if (fromFlashback) FlashbackCardPlayed?.Invoke(card.Owner.Creature, index);

        // Registered before the card reaches the Play pile, so the card shown there already displays the extra Confusion
        if (confusionBonus > 0) MemoryConfusionBonuses[card] = confusionBonus;
        if (fromFlashback) CardsPlayedByFlashback.Add(card);
        try
        {
            await CardPileCmd.Add(card, PileType.Play);
            // Continuity Thread: the played card ends up Exhausted
            if (exhaust) card.ExhaustOnNextPlay = true;
            await CardCmd.AutoPlay(choiceContext, card, null);
        }
        finally
        {
            MemoryConfusionBonuses.Remove(card);
            CardsPlayedByFlashback.Remove(card);
        }
    }

    // ── Confusion ───────────────────────────────────────────────────────────

    /// <summary>
    /// Confuse: Confusion equal to your current Random (1 to 10, 0 without Random) plus 1 for each Flashback, at least 1.
    /// Pure read: also used for card previews.
    /// </summary>
    public static int ConfuseAmount(Creature creature, int extraFlashback = 0)
    {
        var random = creature.GetPower<Powers.Random>()?.GetCurrentAmount() ?? 0;
        return Math.Max(1, random + GetFlashback(creature) + extraFlashback);
    }

    /// <summary>Confuse the target: apply <see cref="ConfuseAmount"/> Confusion (the card is the source).</summary>
    public static async Task Confuse(PlayerChoiceContext choiceContext, CardModel card, Creature target)
    {
        if (!target.IsAlive) return;
        var owner = card.Owner.Creature;
        await PowerCmd.Apply<Confusion>(choiceContext, target, ConfuseAmount(owner), owner, card);
    }

    /// <summary>Confuse ALL enemies (one application each, same amount).</summary>
    public static async Task ConfuseAll(PlayerChoiceContext choiceContext, CardModel card)
    {
        var owner = card.Owner.Creature;
        if (owner.CombatState is null) return;
        await PowerCmd.Apply<Confusion>(choiceContext, owner.CombatState.HittableEnemies.ToList(), ConfuseAmount(owner), owner, card);
    }

    /// <summary>
    /// What one Confuse from this card would apply to the target right now, with the giver's modifiers
    /// (Memory's Flashback bonus...). For the in-combat previews. <paramref name="extraFlashback"/> = Flashback the card
    /// gains before it Confuses.
    /// </summary>
    public static decimal ConfusePreview(CardModel card, Creature? target = null, int extraFlashback = 0) =>
        PreviewHelper.ModifiedConfusion(card, ConfuseAmount(card.Owner.Creature, extraFlashback), target);

    /// <summary>
    /// Applies a power to ALL hittable enemies.
    /// </summary>
    public static async Task ApplyToAllEnemies<T>(PlayerChoiceContext choiceContext, Creature applier, decimal amount, CardModel? source) where T : PowerModel
    {
        if (applier.CombatState is null || amount <= 0) return;
        await PowerCmd.Apply<T>(choiceContext, applier.CombatState.HittableEnemies.ToList(), amount, applier, source);
    }

    // ── Card helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// A colored card is a card that isn't Colorless, a Status or a Curse.
    /// </summary>
    public static bool IsColored(CardModel card)
    {
        return card.Type is not (CardType.Status or CardType.Curse) && !card.Pool.IsColorless;
    }

    /// <summary>
    /// Slimy or Very Slimy (Very Slimy cards count as Slimy).
    /// </summary>
    public static bool IsSlimy(CardModel card)
    {
        return card.Keywords.Contains(SlalCardKeywords.Slimy) || card.Keywords.Contains(SlalCardKeywords.VerySlimy);
    }

    /// <summary>
    /// Forms from this mod carry the Form tag; base game Forms (Demon Form, etc.) don't, so they are recognized by their name.
    /// </summary>
    public static bool IsFormPower(CardModel card)
    {
        return card.Type == CardType.Power
            && (card.Tags.Contains(SlalCardTags.Form) || card.Id.Entry.EndsWith("FORM", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The card's current energy cost (0 for X-cost cards).
    /// </summary>
    public static int GetEnergyCost(CardModel card)
    {
        return card.EnergyCost.CostsX ? 0 : Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.All));
    }

    /// <summary>
    /// Number of different cards: copies of a card count once, upgraded or not.
    /// </summary>
    public static int CountDifferentCards(IEnumerable<CardModel> cards)
    {
        return cards.Select(c => c.Id).Distinct().Count();
    }

    public static bool IsNativeToSlal(CardModel card)
    {
        return card is SlalTheEndlessCard;
    }

    /// <summary>
    /// Picks up to <paramref name="count"/> random colored cards from the given pile.
    /// </summary>
    public static List<CardModel> PickRandomColoredCards(Player player, PileType pile, int count, Func<CardModel, bool>? filter = null)
    {
        return PickRandomCards(player, pile, count, c => IsColored(c) && (filter?.Invoke(c) ?? true));
    }

    /// <summary>
    /// Picks up to <paramref name="count"/> random cards from the given pile.
    /// </summary>
    public static List<CardModel> PickRandomCards(Player player, PileType pile, int count, Func<CardModel, bool>? filter = null)
    {
        var candidates = pile.GetPile(player).Cards
            .Where(c => filter?.Invoke(c) ?? true)
            .ToList();

        return candidates.TakeRandom(count, player.RunState.Rng.CombatCardSelection).ToList();
    }

    /// <summary>
    /// Puts up to <paramref name="count"/> random colored cards from the Discard Pile into the Hand.
    /// </summary>
    public static async Task<List<CardModel>> PutRandomColoredCardsFromDiscardIntoHand(Player player, int count, Func<CardModel, bool>? filter = null)
    {
        var cards = PickRandomColoredCards(player, PileType.Discard, count, filter);
        foreach (var card in cards)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
        return cards;
    }

    /// <summary>
    /// The cards a random card creation can pick from for this player.
    /// The character's own cards. Slal never creates Colorless cards.
    /// </summary>
    public static IEnumerable<CardModel> GetRandomCardOptions(Player player)
    {
        return GetCardsFromPools(player, [player.Character.CardPool]);
    }

    /// <summary>
    /// Every character's card pool, including the modded characters.
    /// </summary>
    public static IEnumerable<CardPoolModel> AllCharacterCardPools => [
        ..ModelDb.AllCharacterCardPools,
        ModelDb.CardPool<ShionTheBruiserCardPool>(),
        ModelDb.CardPool<SlalTheEndlessCardPool>(),
        ModelDb.CardPool<SeelsTheRecklessCardPool>(),
        ModelDb.CardPool<FryTheCommanderCardPool>(),
    ];

    /// <summary>
    /// Cards from any character (or only the other characters). Never Colorless cards.
    /// </summary>
    public static IEnumerable<CardModel> GetCharacterCardOptions(Player player, bool includeOwnCharacter)
    {
        var pools = AllCharacterCardPools.Where(p => includeOwnCharacter || p.Id != player.Character.CardPool.Id);
        return GetCardsFromPools(player, pools);
    }

    public static IEnumerable<CardModel> GetCardsFromPools(Player player, IEnumerable<CardPoolModel> pools)
    {
        return pools
            .DistinctBy(p => p.Id)
            .SelectMany(p => p.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint))
            .Distinct();
    }

    /// <summary>
    /// "Random non-Rare card": Common or Uncommon, and also Rare with Creative Spirit.
    /// </summary>
    public static bool HasRandomCardRarity(Player player, CardModel card)
    {
        return card.Rarity is CardRarity.Common or CardRarity.Uncommon
            || (card.Rarity == CardRarity.Rare && player.Creature.HasPower<CreativeSpirit>());
    }

    /// <summary>
    /// Shows <paramref name="count"/> random cards from the options (skippable) and adds the chosen one into the Hand.
    /// With <paramref name="freeThisTurn"/>, it is made free this turn before being added (so Sparrow Form doesn't trigger on it).
    /// </summary>
    public static async Task<CardModel?> ChooseCardToAddToHand(PlayerChoiceContext choiceContext, Player player, IEnumerable<CardModel> options, int count, bool upgraded, bool freeThisTurn = false)
    {
        var cards = CreateRandomCards(player, count, upgraded, options.Where(c => c.CanBeGeneratedInCombat));
        if (cards.Count == 0) return null;

        var chosen = await ChooseOneSkippable(choiceContext, cards, player);
        if (chosen != null)
        {
            if (freeThisTurn && !chosen.EnergyCost.CostsX) chosen.SetToFreeThisTurn();
            await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, player);
        }
        return chosen;
    }

    /// <summary>
    /// Pick one of <paramref name="cards"/> or skip. The choose-a-card screen only fits 3 cards,
    /// so more than that (e.g. Mimic 4+) use a skippable grid instead.
    /// </summary>
    public static async Task<CardModel?> ChooseOneSkippable(PlayerChoiceContext choiceContext, IReadOnlyList<CardModel> cards, Player player)
    {
        if (cards.Count <= 3)
        {
            return await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, player, canSkip: true);
        }

        var prefs = new CardSelectorPrefs(new LocString("card_selection", "SHIONTHEBRUISER-TO_ADD_TO_HAND"), 0, 1);
        return (await CardSelectCmd.FromSimpleGrid(choiceContext, cards, player, prefs)).FirstOrDefault();
    }

    /// <summary>
    /// Shows <paramref name="count"/> random cards from the options plus a random Goofball Token Power (skippable)
    /// and adds the chosen one into the Hand.
    /// </summary>
    public static async Task<CardModel?> ChooseCardOrGoofballToAddToHand(PlayerChoiceContext choiceContext, Player player, IEnumerable<CardModel> options, int count, bool upgraded)
    {
        var cards = CreateRandomCards(player, count, upgraded, options.Where(c => c.CanBeGeneratedInCombat));
        cards.Add(CreateGoofballTokenPower(player, upgraded));

        var chosen = await ChooseOneSkippable(choiceContext, cards, player);
        if (chosen != null)
        {
            await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, player);
        }
        return chosen;
    }

    // ── Shapeshift / Mimic ──────────────────────────────────────────────────

    private static async Task TriggerCardsDiscovered(PlayerChoiceContext choiceContext, Player player, int count)
    {
        if (count <= 0 || player.Creature.CombatState is not { } combatState) return;
        foreach (var listener in combatState.IterateHookListeners().OfType<ISlalDiscoveryListener>().ToList())
        {
            await listener.AfterCardsDiscovered(choiceContext, player, count);
        }
    }

    /// <summary>
    /// Shapeshift: adds <paramref name="count"/> random Goofball Token Powers into the Hand (all different if possible).
    /// Shapeshift+ (<paramref name="upgraded"/>): they are upgraded.
    /// </summary>
    public static async Task<List<CardModel>> Shapeshift(PlayerChoiceContext choiceContext, Player player, int count = 1, bool upgraded = false)
    {
        if (count <= 0) return [];

        var powers = CreateDifferentGoofballTokenPowers(player, count, upgraded);
        foreach (var power in powers)
        {
            await AddShapeshiftedPower(choiceContext, player, power);
        }
        return powers;
    }

    /// <summary>
    /// Adds a Goofball Token Power created by a Shapeshift into the Hand and triggers the Shapeshift effects.
    /// </summary>
    public static async Task AddShapeshiftedPower(PlayerChoiceContext choiceContext, Player player, CardModel power)
    {
        await CardPileCmd.AddGeneratedCardToCombat(power, PileType.Hand, player);
        await TriggerCardsDiscovered(choiceContext, player, 1);
    }


    /// <summary>
    /// Non-Rare cards from other characters (Creative Spirit allows Rare cards).
    /// </summary>
    public static IEnumerable<CardModel> GetMimicOptions(Player player)
    {
        return GetCharacterCardOptions(player, includeOwnCharacter: false).Where(c => HasRandomCardRarity(player, c));
    }

    /// <summary>
    /// Mimic X: choose 1 of X random non-Rare cards from other characters to add into your Hand (can be skipped).
    /// </summary>
    public static async Task<CardModel?> Mimic(PlayerChoiceContext choiceContext, Player player, int count, bool upgraded = false)
    {
        var chosen = await ChooseCardToAddToHand(choiceContext, player, GetMimicOptions(player), count, upgraded);
        await TriggerCardsDiscovered(choiceContext, player, count);
        return chosen;
    }

    /// <summary>
    /// "Choose to Mimic X or Shapeshift": one screen with the X Mimic cards and a Goofball Token Power (can be skipped).
    /// When Flashback plays <paramref name="source"/>, it always Shapeshifts instead (no choice).
    /// </summary>
    public static async Task<CardModel?> MimicOrShapeshift(PlayerChoiceContext choiceContext, Player player, int count, bool upgraded = false, CardModel? source = null)
    {
        if (IsPlayedByFlashback(source))
        {
            return (await Shapeshift(choiceContext, player, 1, upgraded)).FirstOrDefault();
        }

        var chosen = await ChooseCardOrGoofballToAddToHand(choiceContext, player, GetMimicOptions(player), count, upgraded);
        await TriggerCardsDiscovered(choiceContext, player, count + 1); // the Goofball Token Power is shown too
        return chosen;
    }

    // ── Goofball Token Powers ───────────────────────────────────────────────

    public static IReadOnlyList<CardModel> GoofballTokenPowers => [
        ModelDb.Card<SlalSwordForm>(),
        ModelDb.Card<SlalOctopusForm>(),
        ModelDb.Card<SlalBoxOfNailsForm>(),
        ModelDb.Card<SlalBumperForm>(),
        ModelDb.Card<SlalVentilatorForm>(),
        ModelDb.Card<SlalSqueakySquirrelForm>(),
    ];

    /// <summary>
    /// Powers created by Creativity Unbound. They aren't Goofball Token Powers.
    /// </summary>
    public static IReadOnlyList<CardModel> CreativityUnboundTokenPowers => [
        ModelDb.Card<SlalGenieForm>(),
        ModelDb.Card<SlalSarcophagusForm>(),
        ModelDb.Card<SlalSparrowForm>(),
        ModelDb.Card<SlalTelevisionForm>(),
    ];

    public static bool IsGoofballTokenPower(CardModel card)
    {
        return GoofballTokenPowers.Any(c => c.Id == card.Id);
    }

    /// <summary>
    /// Creates a random Goofball Token Power, avoiding the last one given if possible.
    /// </summary>
    public static CardModel CreateGoofballTokenPower(Player player, bool upgraded, ModelId? lastGiven = null)
    {
        return CreateTokenAvoiding(player, GoofballTokenPowers, lastGiven, upgraded);
    }

    /// <summary>
    /// Creates <paramref name="count"/> random Goofball Token Powers, all different if possible.
    /// </summary>
    public static List<CardModel> CreateDifferentGoofballTokenPowers(Player player, int count, bool upgraded)
    {
        var canonicalOptions = GoofballTokenPowers;
        List<CardModel> remaining = [..canonicalOptions];
        List<CardModel> created = [];
        for (var i = 0; i < count; i++)
        {
            if (remaining.Count == 0) remaining.AddRange(canonicalOptions);

            var chosen = player.RunState.Rng.CombatCardGeneration.NextItem(remaining)!;
            remaining.Remove(chosen);

            var card = player.Creature.CombatState!.CreateCard(chosen, player);
            if (upgraded && card.IsUpgradable)
            {
                CardCmd.Upgrade(card);
            }
            created.Add(card);
        }
        return created;
    }

    /// <summary>
    /// Creates random cards (not added to any pile yet).
    /// </summary>
    public static List<CardModel> CreateRandomCards(Player player, int count, bool upgraded, IEnumerable<CardModel>? options = null)
    {
        var cards = CardFactory.GetDistinctForCombat(
            player,
            options ?? GetRandomCardOptions(player),
            count,
            player.RunState.Rng.CombatCardGeneration
        ).ToList();

        if (upgraded)
        {
            foreach (var card in cards.Where(c => c.IsUpgradable))
            {
                CardCmd.Upgrade(card);
            }
        }

        return cards;
    }

    /// <summary>
    /// Creates one of the given token cards, avoiding the last one that was given if possible.
    /// </summary>
    public static CardModel CreateTokenAvoiding(Player player, IReadOnlyList<CardModel> canonicalOptions, ModelId? lastGiven, bool upgraded)
    {
        var options = canonicalOptions.Where(c => c.Id != lastGiven).ToList();
        if (options.Count == 0) options = canonicalOptions.ToList();

        var chosen = player.RunState.Rng.CombatCardGeneration.NextItem(options)!;
        var card = player.Creature.CombatState!.CreateCard(chosen, player);
        if (upgraded && card.IsUpgradable)
        {
            CardCmd.Upgrade(card);
        }
        return card;
    }

    /// <summary>
    /// Creates a card of type T, upgraded if needed.
    /// </summary>
    public static CardModel CreateCard<T>(Player player, bool upgraded = false) where T : CardModel
    {
        var card = player.Creature.CombatState!.CreateCard<T>(player);
        if (upgraded && card.IsUpgradable)
        {
            CardCmd.Upgrade(card);
        }
        return card;
    }

    /// <summary>
    /// Steady: the card gains Retain.
    /// </summary>
    public static void MakeSteady(CardModel card)
    {
        CardCmd.Enchant<Steady>(card, 1);
    }

    // ── Multiplayer ─────────────────────────────────────────────────────────

    public static string GetPlayerName(Player player)
    {
        return PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, player.NetId);
    }

    /// <summary>
    /// Creates a copy of the card for another player, at the same upgrade level (plus one if <paramref name="upgradeOnce"/>).
    /// Its Enchantment and added or removed Keywords are kept. Other in-combat changes (cost...) aren't copied.
    /// </summary>
    public static CardModel CreateCopyForPlayer(CardModel card, Player receiver, bool upgradeOnce = false)
    {
        var copy = receiver.Creature.CombatState!.CreateCard(card.CanonicalInstance, receiver);
        while (copy.CurrentUpgradeLevel < card.CurrentUpgradeLevel && copy.IsUpgradable)
        {
            CardCmd.Upgrade(copy);
        }

        if (card.Enchantment is { } enchantment)
        {
            var copiedEnchantment = ModelDb.GetById<EnchantmentModel>(enchantment.Id).ToMutable();
            if (copiedEnchantment.CanEnchant(copy))
            {
                CardCmd.Enchant(copiedEnchantment, copy, enchantment.Amount);
            }
        }

        // Match the Keywords at the same upgrade level, so the extra upgrade below still applies its own changes.
        var keywords = card.GetKeywordsWithSources(KeywordSources.Local);
        foreach (var keyword in copy.GetKeywordsWithSources(KeywordSources.Local).Except(keywords).ToList())
        {
            copy.RemoveKeyword(keyword);
        }
        foreach (var keyword in keywords.Except(copy.GetKeywordsWithSources(KeywordSources.Local)).ToList())
        {
            copy.AddKeyword(keyword);
        }

        if (upgradeOnce && copy.IsUpgradable)
        {
            CardCmd.Upgrade(copy);
        }
        return copy;
    }

    /// <summary>
    /// "Puts" a card into another player's pile. Cards can't change owner, so the receiver gets a copy
    /// and the original leaves combat (the deck isn't affected).
    /// The copy isn't counted as a card the receiver created. Giving a card to its own owner just moves it.
    /// </summary>
    public static async Task GiveCardToPlayer(CardModel card, Player receiver, PileType pile, bool upgradeOnce = false)
    {
        if (card.Owner == receiver)
        {
            if (upgradeOnce && card.IsUpgradable) CardCmd.Upgrade(card);
            await CardPileCmd.Add(card, pile);
            return;
        }

        var copy = CreateCopyForPlayer(card, receiver, upgradeOnce);
        await CardPileCmd.RemoveFromCombat(card);
        await CardPileCmd.AddGeneratedCardToCombat(copy, pile, null);
    }
}
