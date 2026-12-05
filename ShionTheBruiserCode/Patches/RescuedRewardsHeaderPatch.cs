using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.addons.mega_text;

namespace ShionTheBruiser.ShionTheBruiserCode.Patches;

/// <summary>
/// Shadow Resurgence's rewards after the fight (Events/ShadowResurgence.cs): the rewards screen's header reads
/// "Rescued!" instead of "Loot!", the way vanilla shows "Mugged..." after certain fights. Purely visual.
/// </summary>
[HarmonyPatch(typeof(NRewardsScreen), nameof(NRewardsScreen._Ready))]
public static class RescuedRewardsHeaderPatch
{
    private static readonly HashSet<Player> RescuedPlayers = [];

    private static readonly AccessTools.FieldRef<NRewardsScreen, RewardsSet> RewardsSetRef =
        AccessTools.FieldRefAccess<NRewardsScreen, RewardsSet>("_rewardsSet");

    private static readonly AccessTools.FieldRef<NRewardsScreen, MegaLabel> HeaderLabelRef =
        AccessTools.FieldRefAccess<NRewardsScreen, MegaLabel>("_headerLabel");

    /// <summary>Offers <paramref name="offer"/>'s rewards under the "Rescued!" header.</summary>
    public static async Task Offer(Player player, Func<Task> offer)
    {
        RescuedPlayers.Add(player);
        try
        {
            await offer();
        }
        finally
        {
            RescuedPlayers.Remove(player);
        }
    }

    [HarmonyPostfix]
    public static void Postfix(NRewardsScreen __instance)
    {
        if (RewardsSetRef(__instance) is not { } set || !RescuedPlayers.Contains(set.Player)) return;
        HeaderLabelRef(__instance)?.SetTextAutoSize(
            new LocString("monsters", "SHIONTHEBRUISER-SHADOW_ABBY.RESCUED").GetFormattedText());
    }
}
