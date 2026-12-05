using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using ShionTheBruiser.ShionTheBruiserCode.Ancients;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Shion's Ascension progress, read the same way on every client.
/// The progress save's max Ascension is "highest Ascension unlocked": winning Ascension N unlocks N + 1.
/// </summary>
public static class ShionProgress
{
    /// <summary>This profile's max Ascension with Shion (0 when unknown).</summary>
    public static int LocalMaxAscension
    {
        get
        {
            try
            {
                return SaveManager.Instance?.Progress.GetStatsForCharacter(ModelDb.Character<Character.ShionTheBruiser>().Id)?.MaxAscension ?? 0;
            }
            catch (Exception ex)
            {
                MainFile.Logger.Error($"Could not read Shion's Ascension progress: {ex}");
                return 0;
            }
        }
    }

    /// <summary>
    /// Whether someone in the run cleared Ascension <paramref name="level"/> (or higher) with Shion.
    /// Solo: the local profile. Multiplayer: every player's profile, carried in their unlock state
    /// (<see cref="CosmoUnlockExtras"/>), so all clients agree. Those extras aren't in the run save: after loading
    /// a multiplayer run this is false everywhere.
    /// </summary>
    public static bool HasClearedAscension(IRunState runState, int level)
    {
        var needed = level + 1;
        if (runState.Players.Count <= 1) return LocalMaxAscension >= needed;
        return runState.Players.Any(p => CosmoUnlockExtras.Of(p).ShionMaxAscension >= needed);
    }
}
