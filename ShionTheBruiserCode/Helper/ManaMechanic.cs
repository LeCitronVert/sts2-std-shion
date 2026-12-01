using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Mana X, shared by <see cref="FryManaCard"/> and the Seels cards given Mana by Our Mages Are Different.
/// A card has Mana when it has the <see cref="FryCardKeywords.Mana"/> keyword.
/// - Each play adds X to its Star cost (ExtraCost, combat-only: combat cards are clones of the deck cards).
/// - At the end of its owner's turn, the extra cost goes down by 1, so the cost never drops below the printed one.
/// - Played without enough Stars (not autoplayed), it costs nothing, does nothing, is discarded and its owner gains
///   1 Star. The fizzle is decided in SpendResources (before the result pile is picked) and resolved in OnPlay.
/// </summary>
public static class ManaMechanic
{
    private static readonly SpireField<CardModel, int> ExtraCost = new(() => 0);
    private static readonly SpireField<CardModel, bool> Fizzling = new(() => false);

    private static readonly AccessTools.FieldRef<CardModel, Action?> StarCostChangedRef =
        AccessTools.FieldRefAccess<CardModel, Action?>("StarCostChanged");

    public static bool HasMana(CardModel card) => card.Keywords.Contains(FryCardKeywords.Mana);

    public static int ExtraCostOf(CardModel card) => Math.Max(ExtraCost.Get(card), 0);

    public static bool IsFizzling(CardModel card) => Fizzling.Get(card);

    public static void AddCost(CardModel card, int x)
    {
        if (x <= 0) return;
        SetExtraCost(card, ExtraCostOf(card) + x);
    }

    public static void Decay(CardModel card)
    {
        var extra = ExtraCostOf(card);
        if (extra > 0) SetExtraCost(card, extra - 1);
    }

    public static void Clear(CardModel card)
    {
        if (ExtraCostOf(card) > 0) SetExtraCost(card, 0);
    }

    private static void SetExtraCost(CardModel card, int value)
    {
        ExtraCost.Set(card, value);
        StarCostChangedRef(card)?.Invoke();
    }

    /// <summary>
    /// The owner has fewer Stars than this Mana card costs: playing it would fizzle. Pure read: used by SpendResources
    /// (synced play action) and by the visuals.
    /// </summary>
    public static bool ShouldFizzle(CardModel card) =>
        HasMana(card) && !card.HasStarCostX
        && card.Owner?.PlayerCombatState is { } state && state.Stars < card.GetStarCostWithModifiers();

    internal static void StartFizzle(CardModel card) => Fizzling.Set(card, true);

    /// <summary>From OnPlay: if this play fizzled, gain 1 Star and return true (the card must then do nothing).</summary>
    public static async Task<bool> TryFizzle(CardModel card)
    {
        if (!Fizzling.Get(card)) return false;
        Fizzling.Set(card, false);
        await PlayerCmd.GainStars(1, card.Owner);
        return true;
    }
}

/// <summary>Mana's extra Star cost. Also gives cards without a printed Star cost (-1) one while it's above 0.</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.CurrentStarCost), MethodType.Getter)]
public static class ManaStarCostPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref int __result)
    {
        if (__instance.HasStarCostX) return;
        var extra = ManaMechanic.ExtraCostOf(__instance);
        if (extra > 0) __result = Math.Max(__result, 0) + extra;
    }
}

/// <summary>A Mana card you lack the Stars for can still be played (it will fizzle). Lifts the energy check too.</summary>
[HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.HasEnoughResourcesFor))]
public static class ManaHasEnoughResourcesPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel card, ref UnplayableReason reason, ref bool __result)
    {
        if (__result || (reason & UnplayableReason.StarCostTooHigh) == 0 || !ManaMechanic.HasMana(card)) return;

        reason = UnplayableReason.None;
        __result = true;
    }
}

/// <summary>Only manual plays go through SpendResources: a fizzling play spends nothing.</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
[HarmonyPriority(Priority.First)]
public static class ManaSpendResourcesPatch
{
    [HarmonyPrefix]
    public static bool Prefix(CardModel __instance, ref Task<(int, int)> __result)
    {
        if (!ManaMechanic.ShouldFizzle(__instance)) return true;

        ManaMechanic.StartFizzle(__instance);
        __result = Task.FromResult((0, 0));
        return false;
    }
}
