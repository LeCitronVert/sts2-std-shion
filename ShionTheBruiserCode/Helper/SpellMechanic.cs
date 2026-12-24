using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Spell and Overheating X, shared by <see cref="FrySpellCard"/>, <see cref="FryOverheatingCard"/> and the Seels cards
/// made Spells by Our Mages Are Different.
/// - Overheating X: each play (Replays and autoplays too) adds X to the card's Star cost. It stacks and lasts the combat
///   (ExtraCost, combat-only: combat cards are clones of the deck cards).
/// - Spell: played from the Hand without enough Stars, it's free, but instead of its effect its Star cost goes down by 1
///   until played, and it's discarded. This "fizzle" is decided in SpendResources, which only plays from the Hand go
///   through: an autoplayed Spell always has its effect.
///   It's decided once for the whole play. With Replay, a play that had enough Stars never fizzles on its replays
///   (whatever the first one added to the cost), and a fizzled play has no effect on its replays either (-1 only once).
/// - The discounts "until played" (Cool Down, fizzles) are removed at the end of the next play that doesn't fizzle.
/// </summary>
public static class SpellMechanic
{
    private static readonly SpireField<CardModel, int> ExtraCost = new(() => 0);
    private static readonly SpireField<CardModel, bool> Fizzling = new(() => false);

    private static readonly AccessTools.FieldRef<CardModel, Action?> StarCostChangedRef =
        AccessTools.FieldRefAccess<CardModel, Action?>("StarCostChanged");

    public static bool IsSpell(CardModel card) => card.Keywords.Contains(FryCardKeywords.Spell);

    public static int ExtraCostOf(CardModel card) => Math.Max(ExtraCost.Get(card), 0);

    public static bool IsFizzling(CardModel card) => Fizzling.Get(card);

    /// <summary>Times each player increased the Star cost of a card this combat (Door Slam of Rage).</summary>
    private static readonly SpireField<PlayerCombatState, int> CostIncreases = new(() => 0);

    public static int TimesCostIncreased(Player? player) =>
        player?.PlayerCombatState is { } state ? CostIncreases.Get(state) : 0;

    /// <summary>
    /// The card's owner increases its Star cost by X for the rest of the combat, then the effects that care about it
    /// trigger (<see cref="IFryListener.AfterStarCostIncreased"/>).
    /// </summary>
    public static async Task IncreaseCost(PlayerChoiceContext choiceContext, CardModel card, int x)
    {
        if (x <= 0 || card.HasStarCostX) return;
        SetExtraCost(card, ExtraCostOf(card) + x);

        var owner = card.Owner;
        if (owner.PlayerCombatState is { } state) CostIncreases.Set(state, CostIncreases.Get(state) + 1);
        if (owner.Creature.CombatState is not { } combatState || owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        foreach (var listener in combatState.IterateHookListeners().OfType<IFryListener>().ToList())
        {
            await listener.AfterStarCostIncreased(choiceContext, card, x);
        }
    }

    public static void Clear(CardModel card)
    {
        if (ExtraCostOf(card) > 0) SetExtraCost(card, 0);
        ClearDiscount(card);
    }

    private static void SetExtraCost(CardModel card, int value)
    {
        ExtraCost.Set(card, value);
        StarCostChangedRef(card)?.Invoke();
    }

    // ── Discounts until played (Cool Down X, fizzles) ───────────────────────

    private static readonly SpireField<CardModel, int> Discount = new(() => 0);

    /// <summary>The Star discount on this card until it's played.</summary>
    public static int DiscountOf(CardModel card) => Math.Max(Discount.Get(card), 0);

    private static void AddDiscount(CardModel card, int x)
    {
        Discount.Set(card, DiscountOf(card) + x);
        StarCostChangedRef(card)?.Invoke();
    }

    /// <summary>
    /// Cool Down X: the Star cost of ALL cards in the owner's Hand goes down by X until they're played. Overheating's
    /// extra cost counts (it's reduced too); the cost never drops below 0. Cards with no Star cost, a Star cost of 0 or
    /// of X are skipped. The affected cards flash, with a short wait to see it (none if no card is affected).
    /// </summary>
    public static async Task CoolDown(Player player, int x)
    {
        if (x <= 0) return;
        var cards = PileType.Hand.GetPile(player).Cards.Where(c => !c.HasStarCostX && c.CurrentStarCost > 0).ToList();
        if (cards.Count == 0) return;

        foreach (var card in cards)
        {
            AddDiscount(card, x);
        }
        CoolDownVfx.Play(player, cards);
        await Cmd.CustomScaledWait(0.2f, 0.35f);
    }

    /// <summary>Played: the discount is gone.</summary>
    internal static void ClearDiscount(CardModel card)
    {
        if (DiscountOf(card) <= 0) return;
        Discount.Set(card, 0);
        StarCostChangedRef(card)?.Invoke();
    }

    /// <summary>
    /// The owner has fewer Stars than this Spell costs: playing it would fizzle. Pure read: used by SpendResources
    /// (synced play action) and by the visuals.
    /// </summary>
    public static bool ShouldFizzle(CardModel card) =>
        IsSpell(card) && !card.HasStarCostX
        && card.Owner?.PlayerCombatState is { } state && state.Stars < card.GetStarCostWithModifiers();

    internal static void StartFizzle(CardModel card) => Fizzling.Set(card, true);

    /// <summary>
    /// From OnPlay: if this play fizzled, return true (the card must then do nothing). The Star cost goes down on the
    /// first play of the series only, and the fizzle ends with its last replay.
    /// </summary>
    public static Task<bool> TryFizzle(CardModel card, CardPlay play)
    {
        if (!Fizzling.Get(card)) return Task.FromResult(false);
        if (play.PlayIndex >= play.PlayCount - 1) Fizzling.Set(card, false);
        if (play.IsFirstInSeries) AddDiscount(card, 1);
        return Task.FromResult(true);
    }
}

/// <summary>Overheating's extra Star cost. Also gives cards without a printed Star cost (-1) one while it's above 0.</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.CurrentStarCost), MethodType.Getter)]
public static class SpellStarCostPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref int __result)
    {
        if (__instance.HasStarCostX) return;
        var extra = SpellMechanic.ExtraCostOf(__instance);
        if (extra > 0) __result = Math.Max(__result, 0) + extra;

        // Cool Down and fizzles: only lower a card that has a Star cost
        var discount = SpellMechanic.DiscountOf(__instance);
        if (discount > 0 && __result > 0) __result = Math.Max(__result - discount, 0);
    }
}

/// <summary>
/// The discounts last until the card is played: removed once the whole play is over, so effects reading the card's Star
/// cost (Fireballs...) see the cost that was paid. A fizzled play keeps them.
/// </summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
public static class DiscountClearPatch
{
    // Read before the play: the fizzle ends during it
    [HarmonyPrefix]
    public static void Prefix(CardModel __instance, out bool __state) => __state = SpellMechanic.IsFizzling(__instance);

    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, bool __state, ref Task __result)
    {
        if (!__state) __result = ClearAfter(__result, __instance);
    }

    private static async Task ClearAfter(Task play, CardModel card)
    {
        await play;
        SpellMechanic.ClearDiscount(card);
    }
}

/// <summary>A Spell you lack the Stars for can still be played (it will fizzle). Lifts the energy check too.</summary>
[HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.HasEnoughResourcesFor))]
public static class SpellHasEnoughResourcesPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel card, ref UnplayableReason reason, ref bool __result)
    {
        if (__result || (reason & UnplayableReason.StarCostTooHigh) == 0 || !SpellMechanic.IsSpell(card)) return;

        reason = UnplayableReason.None;
        __result = true;
    }
}

/// <summary>Only manual plays go through SpendResources: a fizzling play spends nothing.</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
[HarmonyPriority(Priority.First)]
public static class SpellSpendResourcesPatch
{
    [HarmonyPrefix]
    public static bool Prefix(CardModel __instance, ref Task<(int, int)> __result)
    {
        if (!SpellMechanic.ShouldFizzle(__instance)) return true;

        SpellMechanic.StartFizzle(__instance);
        __result = Task.FromResult((0, 0));
        return false;
    }
}
