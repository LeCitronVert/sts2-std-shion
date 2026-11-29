using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Emerald passives' icons are only shown in the creature's power row while it has Rings (without them they do
/// nothing, see <see cref="EmeraldPassive"/>). They come back when Rings are gained and go away when every Ring is lost.
/// Visual only: the powers stay on the creature and stay visible for logic (IsVisibleInternal untouched).
/// The game only checks a power's visibility when its icon is added, so the icons are added / removed by hand here.
/// </summary>
[HarmonyPatch(typeof(NPowerContainer))]
public static class EmeraldPassiveIconPatch
{
    private static readonly AccessTools.FieldRef<NPowerContainer, Creature?> CreatureRef =
        AccessTools.FieldRefAccess<NPowerContainer, Creature?>("_creature");

    private static readonly AccessTools.FieldRef<NPowerContainer, List<NPower>> NodesRef =
        AccessTools.FieldRefAccess<NPowerContainer, List<NPower>>("_powerNodes");

    private static readonly Action<NPowerContainer, PowerModel> AddIcon =
        AccessTools.MethodDelegate<Action<NPowerContainer, PowerModel>>(AccessTools.Method(typeof(NPowerContainer), "Add"));

    private static readonly Action<NPowerContainer, PowerModel> RemoveIcon =
        AccessTools.MethodDelegate<Action<NPowerContainer, PowerModel>>(AccessTools.Method(typeof(NPowerContainer), "Remove"));

    // The Rings power only exists while the creature has at least 1 Ring (spending / losing the last one removes it)
    private static bool HasRings(Creature? creature) => creature?.HasPower<Rings>() ?? false;

    [HarmonyPrefix]
    [HarmonyPatch("Add")]
    public static bool AddPrefix(PowerModel power) => power is not EmeraldPassive || HasRings(power.Owner);

    [HarmonyPostfix]
    [HarmonyPatch("OnPowerApplied")]
    public static void OnPowerAppliedPostfix(NPowerContainer __instance, PowerModel power)
    {
        if (power is not Rings || CreatureRef(__instance) is not { } creature) return;
        var nodes = NodesRef(__instance);
        foreach (var passive in creature.Powers.OfType<EmeraldPassive>().ToList())
        {
            if (nodes.All(n => n.Model != passive)) AddIcon(__instance, passive);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnPowerRemoved")]
    public static void OnPowerRemovedPostfix(NPowerContainer __instance, PowerModel power)
    {
        if (power is not Rings || HasRings(CreatureRef(__instance))) return;
        foreach (var passive in NodesRef(__instance).Select(n => n.Model).OfType<EmeraldPassive>().ToList())
        {
            RemoveIcon(__instance, passive);
        }
    }
}
