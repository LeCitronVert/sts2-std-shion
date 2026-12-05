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
