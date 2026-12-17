using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShionTheBruiser.ShionTheBruiserCode.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Patches;

/// <summary>
/// Great Fortunes: "If this is the only card in your Hand, play it." Checked where the game checks for an empty Hand:
/// after each card or potion fully resolved, and once the turn's cards are drawn. Awaited, same timing on every client.
/// </summary>
[HarmonyPatch]
public static class GreatFortunesAlonePatch
{
    // The private overload: the public one calls it
    private static System.Reflection.MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(CombatManager))
            .Single(m => m.Name == nameof(CombatManager.CheckForEmptyHand) && !m.IsPublic);

    [HarmonyPostfix]
    public static void Postfix(ref Task __result, PlayerChoiceContext choiceContext, Player player)
    {
        __result = PlayAfter(__result, choiceContext, player);
    }

    private static async Task PlayAfter(Task check, PlayerChoiceContext choiceContext, Player player)
    {
        await check;
        await SeelsGreatFortunes.TryPlayAlone(choiceContext, player);
    }
}
