using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using ShionTheBruiser.ShionTheBruiserCode.Ancients;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Patches;

/// <summary>
/// When a new run's players are made (on every client, from the synced lobby unlock states), records whether each
/// player's character already beat the Act 4 Architect on that player's profile: it unlocks the Seek wheel
/// (<see cref="ChaosEmeraldHelper.CanSeekMultiple"/>) for the whole run.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.CreateForNewRun), [typeof(CharacterModel), typeof(UnlockState), typeof(ulong)])]
public static class SeekMultipleRunStartPatch
{
    [HarmonyPostfix]
    public static void Postfix(Player __result, CharacterModel character, UnlockState unlockState)
    {
        try
        {
            var cleared = CosmoUnlockExtras.Of(unlockState).ArchitectClearedBy.Contains(character.Id.Entry);
            ChaosEmeraldHelper.SeekMultiple.Set(__result, cleared);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not read the Architect clears for Seek: {ex}");
        }
    }
}
