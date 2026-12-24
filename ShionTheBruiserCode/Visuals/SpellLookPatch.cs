using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Spells in the Hand that you lack the Stars for (playing them would fizzle) glow red and have their art in black
/// and white. Purely visual: reads the card's state only.
/// </summary>
public static class SpellLook
{
    public static bool WouldFizzle(CardModel card) =>
        card.Pile?.Type == PileType.Hand && SpellMechanic.ShouldFizzle(card);
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.ShouldGlowRed), MethodType.Getter)]
public static class SpellGlowRedPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref bool __result)
    {
        if (!__result && SpellLook.WouldFizzle(__instance)) __result = true;
    }
}

/// <summary>UpdatePortrait runs at the end of both Reload and UpdateVisuals, after the game has set the portrait's material.</summary>
[HarmonyPatch(typeof(NCard), "UpdatePortrait")]
public static class SpellGrayscalePortraitPatch
{
    private static readonly AccessTools.FieldRef<NCard, TextureRect> PortraitRef =
        AccessTools.FieldRefAccess<NCard, TextureRect>("_portrait");

    private static readonly AccessTools.FieldRef<NCard, TextureRect> AncientPortraitRef =
        AccessTools.FieldRefAccess<NCard, TextureRect>("_ancientPortrait");

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        // Hidden/locked cards use the game's blur material: leave it alone.
        if (__instance.Visibility != ModelVisibility.Visible) return;

        var gray = __instance.Model is { } model && SpellLook.WouldFizzle(model);
        Apply(PortraitRef(__instance), gray);
        Apply(AncientPortraitRef(__instance), gray);
    }

    private static void Apply(TextureRect? portrait, bool gray)
    {
        if (portrait == null || !GodotObject.IsInstanceValid(portrait)) return;
        if (gray) portrait.Material = CreatureLook.Grayscale;
        else if (portrait.Material == CreatureLook.Grayscale) portrait.Material = null;
    }
}
