using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Links to the Euden mod (EudenThePrince), without a hard dependency: it may not be installed. Models are looked up by ID,
/// like the Gunvolt mod's (<see cref="GunvoltInterop"/>).
/// </summary>
public static class EudenInterop
{
    public const string ModId = "EudenThePrince";
    public const string CharacterId = "EUDENTHEPRINCE-EUDEN_THE_PRINCE";

    private static bool? _isLoaded;

    public static bool IsLoaded => _isLoaded ??= ModManager.GetLoadedMods().Any(m => m.manifest?.id == ModId);

    /// <summary>Its cards of the event A Dragon's Shape (canonical). Null when the mod isn't installed, or is an older version.</summary>
    public static CardModel? Andromeda => Card("EUDENTHEPRINCE-ANDROMEDA");
    public static CardModel? RenegadeQueen => Card("EUDENTHEPRINCE-RENEGADE_QUEEN");

    private static CardModel? Card(string id) => IsLoaded ? ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == id) : null;
}

/// <summary>
/// The Architect finale's link to the Euden mod (EudenThePrince.EudenThePrinceCode.Visuals.StrifeFinaleInterop), through
/// BaseLib's mod interop. When the mod isn't loaded nothing is patched and this body runs: the "mod missing" fallback.
/// </summary>
[BaseLib.Utils.ModInterop.ModInterop(EudenInterop.ModId, "EudenThePrince.EudenThePrinceCode.Visuals.StrifeFinaleInterop")]
public static class EudenFinaleInterop
{
    /// <summary>
    /// Exalted Glory, Euden's finale attack with his allies, on his visuals (his own, or the ones spawned for the finale).
    /// Calls <paramref name="hit"/> for each of its 8 hits. False when the mod isn't there to play it (then the generic attack
    /// plays instead).
    /// </summary>
    public static Task<bool> ExaltedGlory(Godot.Node2D visuals, MegaCrit.Sts2.Core.Entities.Creatures.Creature target,
        Func<Task> hit) => Task.FromResult(false);
}

/// <summary>Links to the Ran mod (by RingoShintaro), without a hard dependency.</summary>
public static class RanInterop
{
    public const string CharacterId = "RAN-RAN";
}
