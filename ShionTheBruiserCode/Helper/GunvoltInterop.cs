using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Links to the Gunvolt mod (StsGunvoltCopen), without a hard dependency: it may not be installed.
/// Models are looked up by ID. For calling its code, add a BaseLib interop class here
/// (<c>[ModInterop("StsGunvoltCopen", "StsGunvoltCopen.StsGunvoltCopenCode.X")]</c>): BaseLib only patches it when
/// the mod is loaded, so every stub body has to be the "mod missing" fallback.
/// </summary>
public static class GunvoltInterop
{
    public const string ModId = "StsGunvoltCopen";
    private const string DjinnsWishId = "STSGUNVOLTCOPEN-DJINNS_WISH";

    /// <summary>The mod's character icon, for options that need its mark.</summary>
    public const string IconPath = "res://StsGunvoltCopen/images/charui/character_icon_copen_gunvolt.png";

    private static bool? _isLoaded;

    public static bool IsLoaded => _isLoaded ??= ModManager.GetLoadedMods().Any(m => m.manifest?.id == ModId);

    /// <summary>Its Djinn's Wish card (canonical), or null when the mod isn't installed.</summary>
    public static CardModel? DjinnsWish => IsLoaded ? ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == DjinnsWishId) : null;
}

/// <summary>
/// The Architect finale's link to the Gunvolt mod (StsGunvoltCopen.StsGunvoltCopenCode.Visuals.StrifeFinaleInterop), through
/// BaseLib's mod interop. When the mod isn't loaded nothing is patched and these bodies run: the "mod missing" fallback.
/// </summary>
[BaseLib.Utils.ModInterop.ModInterop(GunvoltInterop.ModId, "StsGunvoltCopen.StsGunvoltCopenCode.Visuals.StrifeFinaleInterop")]
public static class GunvoltFinaleInterop
{
    /// <summary>Whether that player is the Copen and Gunvolt duo with Gunvolt Tagged-In (false without the mod).</summary>
    public static bool IsGunvoltTaggedIn(MegaCrit.Sts2.Core.Entities.Players.Player player) => false;

    /// <summary>
    /// Final X-Shredder, the duo's finale attack (cut-in, Lumen, Lola, voltaic chains, astraspheres, the X slash). Calls
    /// <paramref name="hit"/> for each of its hits. Returns false when the mod isn't there to play it (then the generic
    /// attack plays instead).
    /// </summary>
    public static Task<bool> FinalXShredder(MegaCrit.Sts2.Core.Entities.Creatures.Creature owner,
        MegaCrit.Sts2.Core.Entities.Creatures.Creature target, Func<Task> hit) => Task.FromResult(false);

    /// <summary>
    /// Shows the duo's spawned finale visuals as berserk Gunvolt. False when the mod isn't there (or an older version).
    /// </summary>
    public static bool MakeSpawnedBerserk(Godot.Node2D visuals) => false;

    /// <summary>
    /// The same for a duo who isn't in the party: <paramref name="visuals"/> are the duo's visuals spawned for the finale.
    /// False when the mod isn't there (or an older version without it).
    /// </summary>
    public static Task<bool> FinalXShredderSpawned(Godot.Node2D visuals,
        MegaCrit.Sts2.Core.Entities.Creatures.Creature target, Func<Task> hit) => Task.FromResult(false);
}
