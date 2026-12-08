using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using BaseLib.Utils;
using HarmonyLib;
using System.Reflection;
using ShionTheBruiser.ShionTheBruiserCode.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Our Mages Are Different (Team-Up), on Fry.
/// Whenever you lose HP, gain Amount Stars.
/// Whenever a Partner plays an Exhaust card that Blood Bends X, it loses Exhaust (goes to the Discard Pile instead).
/// If X ≥ 1, it also gets Mana X (see <see cref="ManaMechanic"/>): it returns to their Hand with Retain and its Star
/// cost goes up by X. Played without enough Stars, it does nothing (OurMagesManaPatch), is discarded and loses Mana.
/// </summary>
public class OurMagesAreDifferent : TeamUpPower, ISeelsListener
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(FryCardKeywords.Mana), HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    private readonly Dictionary<CardModel, int> _pending = [];

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0 || Owner.IsDead || Owner.Player is not { } player) return;

        Flash();
        await PlayerCmd.GainStars(Amount, player);
    }

    public Task AfterBloodBend(PlayerChoiceContext choiceContext, Player player, int x, CardModel? source)
    {
        if (source is null || x < 0 || !LivingPartners.Contains(player.Creature) || ManaMechanic.IsFizzling(source)) return Task.CompletedTask;
        _pending[source] = x;
        return Task.CompletedTask;
    }

    /// <summary>
    /// A Partner's Mana card played without enough Stars does nothing and is discarded, not Exhausted.
    /// The result pile is picked before OnPlay, while the card is still fizzling (the patch ends it during OnPlay).
    /// </summary>
    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location)
    {
        if (location.pileType != PileType.Exhaust || !OurMagesMana.Has(card) || !ManaMechanic.IsFizzling(card)
            || !card.Keywords.Contains(CardKeyword.Exhaust) || !Partners.Contains(card.Owner.Creature)) return location;
        return location with { pileType = PileType.Discard };
    }

    /// <summary>
    /// Runs while the card is still in the Play pile, before the game sends it to its result pile: moving it out of
    /// the Play pile here skips the Exhaust.
    /// </summary>
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (!_pending.TryGetValue(card, out var x)) return;
        if (cardPlay.PlayIndex < cardPlay.PlayCount - 1) return;
        _pending.Remove(card);

        // Only Exhaust cards on their way to the Exhaust Pile (not Powers, not cards Exhausted by something else).
        if (cardPlay.ResultPile is not PileType.Exhaust || !card.Keywords.Contains(CardKeyword.Exhaust)) return;
        if (card.Pile?.Type is not PileType.Play) return;

        Flash();
        if (x > 0)
        {
            OurMagesMana.Add(card, x);
            await CardPileCmd.Add(card, PileType.Hand);
        }
        else
        {
            await CardPileCmd.Add(card, PileType.Discard);
        }
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return Task.CompletedTask;

        foreach (var partner in Partners.Where(participants.Contains))
        {
            foreach (var card in partner.Player?.PlayerCombatState?.AllCards.Where(OurMagesMana.Has).ToList() ?? [])
            {
                ManaMechanic.Decay(card);
            }
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mana given to Seels' Blood Bend cards by Our Mages Are Different.
/// </summary>
public static class OurMagesMana
{
    private static readonly SpireField<CardModel, bool> Granted = new(() => false);
    private static readonly SpireField<CardModel, bool> AddedRetain = new(() => false);

    public static bool Has(CardModel card) => Granted.Get(card);

    /// <summary>Gives the card Mana (if it doesn't have it yet) and adds X to its Star cost.</summary>
    public static void Add(CardModel card, int x)
    {
        if (!Granted.Get(card))
        {
            Granted.Set(card, true);
            if (!card.Keywords.Contains(FryCardKeywords.Mana)) card.AddKeyword(FryCardKeywords.Mana);
            if (!card.Keywords.Contains(CardKeyword.Retain))
            {
                card.AddKeyword(CardKeyword.Retain);
                AddedRetain.Set(card, true);
            }
        }
        ManaMechanic.AddCost(card, x);
    }

    public static void End(CardModel card)
    {
        Granted.Set(card, false);
        ManaMechanic.Clear(card);
        card.RemoveKeyword(FryCardKeywords.Mana);
        if (AddedRetain.Get(card))
        {
            card.RemoveKeyword(CardKeyword.Retain);
            AddedRetain.Set(card, false);
        }
    }
}

/// <summary>
/// Our Mages Are Different: a Seels Mana card played without enough Stars does nothing but give 1 Star, is discarded and
/// loses its Mana.
/// Patches every Seels card's own OnPlay.
/// </summary>
[HarmonyPatch]
public static class OurMagesManaPatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        return typeof(SeelsTheRecklessCard).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(SeelsTheRecklessCard)))
            .Select(t => AccessTools.DeclaredMethod(t, "OnPlay"))
            .Where(m => m is not null)
            .Cast<MethodBase>();
    }

    [HarmonyPrefix]
    public static bool Prefix(CardModel __instance, object[] __args, ref Task __result)
    {
        if (!OurMagesMana.Has(__instance) || !ManaMechanic.IsFizzling(__instance)) return true;
        if (__args.Length < 2 || __args[1] is not CardPlay play) return true;

        __result = Fizzle(__instance, play);
        return false;
    }

    private static async Task Fizzle(CardModel card, CardPlay play)
    {
        await ManaMechanic.TryFizzle(card, play);
        // Ends with the last replay of the fizzled play
        if (!ManaMechanic.IsFizzling(card)) OurMagesMana.End(card);
    }
}
