using HarmonyLib;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// The cards Flashback can play with the current amount: the Discard Pile's screen, showing only those. Opened from the
/// bulb above the Discard Pile (<see cref="FlashbackDiscardIndicatorPatch"/>). Local and visual only.
/// </summary>
[HarmonyPatch(typeof(NCardPileScreen), "OnPileContentsChanged")]
public static class FlashbackCardsScreen
{
    private const string Table = "combat_messages";
    private const string Key = "SHIONTHEBRUISER-FLASHBACK_CARDS";

    /// <summary>The screens opened from the bulb, and whose cards they show.</summary>
    private static readonly ConditionalWeakTable<NCardPileScreen, Player> Screens = new();

    /// <summary>Set while the screen opens: it fills its grid before we get it back.</summary>
    private static Player? _opening;

    private static readonly AccessTools.FieldRef<NCardPileScreen, NCardGrid> Grid =
        AccessTools.FieldRefAccess<NCardPileScreen, NCardGrid>("_grid");
    private static readonly AccessTools.FieldRef<NCardPileScreen, MegaRichTextLabel> BottomLabel =
        AccessTools.FieldRefAccess<NCardPileScreen, MegaRichTextLabel>("_bottomLabel");

    public static void Open(Player player)
    {
        if (!CombatManager.Instance.IsInProgress) return;
        if (NTargetManager.Instance.IsInSelection) NTargetManager.Instance.CancelTargeting();

        if (PlayableCards(player).Count == 0)
        {
            if (NCapstoneContainer.Instance is { InUse: true } open) open.Close();
            ThinkCmd.Play(new LocString(Table, Key + ".none"), player.Creature);
            return;
        }

        _opening = player;
        try
        {
            var screen = NCardPileScreen.ShowScreen(PileType.Discard.GetPile(player), []);
            var info = new LocString(Table, Key + ".info");
            info.Add("Amount", SlalMechanicsHelper.GetFlashback(player.Creature));
            BottomLabel(screen).Text = "[center]" + info.GetFormattedText();
        }
        finally
        {
            _opening = null;
        }
    }

    /// <summary>Same rules as <see cref="SlalMechanicsHelper.PlayFromFlashback"/>.</summary>
    private static List<CardModel> PlayableCards(Player player)
    {
        var creature = player.Creature;
        if (creature.HasPower<MemoryBlocked>()) return [];
        var discard = PileType.Discard.GetPile(player).Cards;
        if (creature.HasPower<ContinuityThread>()) return discard.Where(SlalMechanicsHelper.CanBePlayedByContinuityThread).ToList();
        var flashback = SlalMechanicsHelper.GetFlashback(creature);
        return discard
            .Where(c => SlalMechanicsHelper.CanBePlayedByFlashback(player, c) && SlalMechanicsHelper.GetEnergyCost(c) <= flashback)
            .ToList();
    }

    [HarmonyPrefix]
    public static bool Prefix(NCardPileScreen __instance)
    {
        if (_opening is { } opening) Screens.AddOrUpdate(__instance, opening);
        if (!Screens.TryGetValue(__instance, out var player)) return true;
        Grid(__instance).SetCards(PlayableCards(player), PileType.Discard, [SortingOrders.Ascending]);
        return false;
    }
}
