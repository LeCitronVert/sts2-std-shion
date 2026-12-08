using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.addons.mega_text;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Patches;

/// <summary>
/// Avatar (Blue Emerald Power): the chosen card shows "X" as its energy cost in the Hand (it costs all your energy),
/// and a "Replay X times" line with the current X. Visual/text only: the cost itself is set by
/// <see cref="EmeraldAvatarBurst.TryModifyEnergyCostInCombat"/>.
/// </summary>
[HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
public static class AvatarEnergyCostLabelPatch
{
    private static readonly AccessTools.FieldRef<NCard, MegaLabel> EnergyLabel = AccessTools.FieldRefAccess<NCard, MegaLabel>("_energyLabel");

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        try
        {
            if (!EmeraldAvatarBurst.IsAvatarCardInHand(__instance.Model)) return;
            if (EnergyLabel(__instance) is { } label && GodotObject.IsInstanceValid(label)) label.SetTextAutoSize("X");
        }
        catch (Exception) { /* a card mid-transition: leave the label as is */ }
    }
}

[HarmonyPatch]
public static class AvatarReplayTextPatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(CardModel))
            .First(m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);

    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref string __result)
    {
        if (!EmeraldAvatarBurst.IsAvatarCardInHand(__instance)) return;

        var line = new LocString("cards", "SHIONTHEBRUISER-EMERALD_POWER_AVATAR.chosenText");
        line.Add("X", __instance.Owner.PlayerCombatState?.Energy ?? 0);
        __result += "\n" + line.GetFormattedText();
    }
}
