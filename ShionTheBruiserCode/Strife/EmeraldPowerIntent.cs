using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Architect's "Emerald Power" intent (a Buff): his summons' Emerald Challenges gain 1 stack. Its icon is a
/// shadowed emerald in a fiery aura (images/ui/intents/emerald_power.png), a still picture: <see cref="EmeraldPowerIntentPatch"/>
/// puts it on the intent node in place of the Buff animation.
/// </summary>
public sealed class EmeraldPowerIntent : AbstractIntent
{
    public static string IconPath => Path.Join(MainFile.ResPath, "images", "ui", "intents", "emerald_power.png");

    private static Texture2D? _icon;

    public static Texture2D? Icon => _icon ??= ResourceLoader.Exists(IconPath) ? GD.Load<Texture2D>(IconPath) : null;

    public override IntentType IntentType => IntentType.Buff;

    protected override string IntentPrefix => "SHIONTHEBRUISER-EMERALD_POWER";

    // Loaded here, not through the game's preload cache (which only knows its own intent atlas)
    protected override string? SpritePath => null;

    public override IEnumerable<string> AssetPaths => [];

    public override Texture2D? GetTexture(IEnumerable<Creature> targets, Creature owner) => Icon;

    /// <summary>A real intent animation (an unknown name throws in IntentAnimData); the patch swaps it for the icon.</summary>
    public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "buff";
}

/// <summary>Visual only: an <see cref="EmeraldPowerIntent"/> shows its still icon instead of the Buff animation.</summary>
[HarmonyPatch(typeof(NIntent), "UpdateVisuals")]
public static class EmeraldPowerIntentPatch
{
    private const string AnimationKey = "shionthebruiser_emerald_power";

    private static readonly AccessTools.FieldRef<NIntent, AbstractIntent> IntentRef = AccessTools.FieldRefAccess<NIntent, AbstractIntent>("_intent");
    private static readonly AccessTools.FieldRef<NIntent, Sprite2D> SpriteRef = AccessTools.FieldRefAccess<NIntent, Sprite2D>("_intentSprite");
    private static readonly AccessTools.FieldRef<NIntent, List<Texture2D>> FramesRef = AccessTools.FieldRefAccess<NIntent, List<Texture2D>>("_animationFrames");
    private static readonly AccessTools.FieldRef<NIntent, string?> AnimationNameRef = AccessTools.FieldRefAccess<NIntent, string?>("_animationName");

    [HarmonyPostfix]
    public static void Postfix(NIntent __instance)
    {
        if (IntentRef(__instance) is not EmeraldPowerIntent || EmeraldPowerIntent.Icon is not { } icon) return;
        // No frames: _Process leaves the sprite alone. A name no real intent uses, so the next real intent reloads its frames
        FramesRef(__instance).Clear();
        AnimationNameRef(__instance) = AnimationKey;
        SpriteRef(__instance).Texture = icon;
    }
}
