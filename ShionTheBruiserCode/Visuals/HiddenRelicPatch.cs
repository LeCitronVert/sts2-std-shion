using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Hides <see cref="IHiddenRelic"/> relics from the relic bar. Their holder is still created (the game looks it up when
/// the relic is animated or removed) but never shown, so the bar's flow layout skips it.
/// </summary>
[HarmonyPatch(typeof(NRelicInventory), "Add")]
public static class HiddenRelicPatch
{
    [HarmonyPostfix]
    public static void Postfix(NRelicInventory __instance, RelicModel relic)
    {
        if (relic is not IHiddenRelic) return;
        foreach (var holder in __instance.RelicNodes)
        {
            if (holder.Relic?.Model != relic) continue;
            holder.Visible = false;
            holder.FocusMode = Control.FocusModeEnum.None;
        }
    }
}
