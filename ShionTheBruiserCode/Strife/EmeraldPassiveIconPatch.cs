using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Emerald passives' icons are only shown in the creature's power row while it has enough Rings for them (each
/// passive's own <see cref="EmeraldPassive.RingCost"/>, which goes up every time it applies; without them they do
/// nothing, see <see cref="EmeraldPassive"/>). They come back when enough Rings are gained and go away when there are
/// too few. Visual only: the powers stay on the creature and stay visible for logic (IsVisibleInternal untouched).
/// The game only checks a power's visibility when its icon is added, so the icons are added / removed by hand here,
/// whenever the Rings power is applied, removed, or its amount changes. A passive raises its cost before spending, so
/// the refresh that spending triggers already sees the new cost.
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

    /// <summary>The Rings amount-change handlers each container subscribed to its creature (to unsubscribe them).</summary>
    private sealed class Handlers(Creature creature, Action<PowerModel, int, bool> increased, Action<PowerModel, bool> decreased)
    {
        public readonly Creature Creature = creature;
        public readonly Action<PowerModel, int, bool> Increased = increased;
        public readonly Action<PowerModel, bool> Decreased = decreased;
    }

    private static readonly ConditionalWeakTable<NPowerContainer, Handlers> Subscribed = new();

    [HarmonyPrefix]
    [HarmonyPatch("Add")]
    public static bool AddPrefix(PowerModel power) => power is not EmeraldPassive passive || passive.HasRings;

    [HarmonyPostfix]
    [HarmonyPatch("OnPowerApplied")]
    public static void OnPowerAppliedPostfix(NPowerContainer __instance, PowerModel power)
    {
        if (power is Rings) Refresh(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnPowerRemoved")]
    public static void OnPowerRemovedPostfix(NPowerContainer __instance, PowerModel power)
    {
        if (power is Rings) Refresh(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch("ConnectCreatureSignals")]
    public static void ConnectCreatureSignalsPostfix(NPowerContainer __instance)
    {
        Unsubscribe(__instance);
        if (CreatureRef(__instance) is not { } creature) return;
        var handlers = new Handlers(creature,
            (power, _, _) => { if (power is Rings) Refresh(__instance); },
            (power, _) => { if (power is Rings) Refresh(__instance); });
        creature.PowerIncreased += handlers.Increased;
        creature.PowerDecreased += handlers.Decreased;
        Subscribed.AddOrUpdate(__instance, handlers);
    }

    [HarmonyPostfix]
    [HarmonyPatch("_ExitTree")]
    public static void ExitTreePostfix(NPowerContainer __instance) => Unsubscribe(__instance);

    private static void Unsubscribe(NPowerContainer container)
    {
        if (!Subscribed.TryGetValue(container, out var handlers)) return;
        handlers.Creature.PowerIncreased -= handlers.Increased;
        handlers.Creature.PowerDecreased -= handlers.Decreased;
        Subscribed.Remove(container);
    }

    /// <summary>Shows each passive the creature can afford, hides the others.</summary>
    private static void Refresh(NPowerContainer container)
    {
        if (!GodotObject.IsInstanceValid(container) || CreatureRef(container) is not { } creature) return;
        var nodes = NodesRef(container);
        foreach (var passive in creature.Powers.OfType<EmeraldPassive>().ToList())
        {
            var shown = nodes.Any(n => n.Model == passive);
            if (passive.HasRings && !shown) AddIcon(container, passive);
            else if (!passive.HasRings && shown) RemoveIcon(container, passive);
        }
    }
}
