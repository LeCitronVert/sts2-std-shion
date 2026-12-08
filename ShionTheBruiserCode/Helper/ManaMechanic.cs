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
///   It's decided once for the whole play: with Replay, a fizzled play fizzles on every replay too (still 1 Star,
///   discarded once), and a play that had enough Stars plays normally on every replay (the cost added by the first
///   one never turns the replays into fizzles).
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

    // ── Cool Down X ─────────────────────────────────────────────────────────

    private static readonly SpireField<CardModel, int> CoolDownDiscount = new(() => 0);

    /// <summary>The Star discount Cool Down put on this card (until it's played).</summary>
    public static int CoolDownDiscountOf(CardModel card) => Math.Max(CoolDownDiscount.Get(card), 0);

    /// <summary>
    /// Cool Down X: the Star cost of ALL cards in the owner's Hand goes down by X until they're played. Mana's extra cost
    /// counts (it's reduced too); the cost never drops below 0. Cards with no Star cost or a Star cost of X are skipped.
    /// </summary>
    public static void CoolDown(Player player, int x)
    {
        if (x <= 0) return;
        foreach (var card in PileType.Hand.GetPile(player).Cards.ToList())
        {
            if (card.HasStarCostX || card.CurrentStarCost <= 0) continue;
            CoolDownDiscount.Set(card, CoolDownDiscountOf(card) + x);
            StarCostChangedRef(card)?.Invoke();
        }
    }

    /// <summary>Played: the Cool Down discount is gone (called once the play has paid its cost).</summary>
    internal static void ClearCoolDown(CardModel card)
    {
        if (CoolDownDiscountOf(card) <= 0) return;
        CoolDownDiscount.Set(card, 0);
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

    /// <summary>
    /// From OnPlay: if this play fizzled, return true (the card must then do nothing). The Star comes on the first
    /// play of the series only, and the fizzle ends with its last replay.
    /// </summary>
    public static async Task<bool> TryFizzle(CardModel card, CardPlay play)
    {
        if (!Fizzling.Get(card)) return false;
        if (play.PlayIndex >= play.PlayCount - 1) Fizzling.Set(card, false);
        if (play.IsFirstInSeries) await PlayerCmd.GainStars(1, card.Owner);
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

        // Cool Down: only lowers a card that has a Star cost
        var discount = ManaMechanic.CoolDownDiscountOf(__instance);
        if (discount > 0 && __result > 0) __result = Math.Max(__result - discount, 0);
    }
}

/// <summary>Cool Down lasts until the card is played: cleared as the play starts (its cost is already paid).</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
public static class CoolDownClearPatch
{
    [HarmonyPrefix]
    public static void Prefix(CardModel __instance) => ManaMechanic.ClearCoolDown(__instance);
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
