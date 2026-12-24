using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// When a player is KO'd, their Abby or Mega Abby turns white, shrinks into a small ball, returns to them and vanishes
/// (scenes/fx/abby_recall.tscn). She comes back out if they're revived. Purely visual: the pet itself stays in combat.
/// </summary>
public static class AbbyRecall
{
    private const string NodeName = "AbbyRecall";

    private static readonly string ScenePath = Path.Join(MainFile.ResPath, "scenes", "fx", "abby_recall.tscn");

    private static IEnumerable<NCreatureVisuals> AbbiesOf(NCreature player) =>
        player.Entity.Pets
            .Where(pet => pet.Monster is AbbyMonster)
            .Select(pet => NCombatRoom.Instance?.GetCreatureNode(pet)?.Visuals)
            .OfType<NCreatureVisuals>();

    private static void Recall(NCreature player)
    {
        foreach (var visuals in AbbiesOf(player))
        {
            if (visuals.GetNodeOrNull(NodeName) != null || AbbyVisuals.Sprite(visuals) is not { } sprite) continue;
            var recall = GD.Load<PackedScene>(ScenePath).Instantiate<Node2D>();
            recall.Name = NodeName;
            visuals.AddChild(recall);
            recall.Call("recall", sprite, player.Visuals.Bounds);
        }
    }

    private static void Release(NCreature player)
    {
        foreach (var visuals in AbbiesOf(player)) visuals.GetNodeOrNull(NodeName)?.Call("release");
    }

    // A failed effect must never interrupt a death or a revival
    private static void Try(Action<NCreature> effect, NCreature node)
    {
        if (!node.Entity.IsPlayer) return;
        try
        {
            effect(node);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Abby's recall: {ex}");
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    public static class DeathPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCreature __instance) => Try(Recall, __instance);
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartReviveAnim))]
    public static class RevivePatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCreature __instance) => Try(Release, __instance);
    }
}
