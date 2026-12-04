using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// One-off visual effects of Slal's cards, drawn in code (scenes/fx/*.gd). Visual only, never touches the game state:
/// every client plays them on its own when the card resolves.
/// <list type="bullet">
/// <item>Elaborate Flourish: Slal whirls on herself with colorful streaks (scenes/fx/whirl.tscn).</item>
/// <item>Anvil Gag / Funny Gag: an anvil or a flower pot falls on the target's head (scenes/fx/falling_gag.tscn),
/// leaving it a bit flatter for the rest of the combat (builds up with every gag, the anvil 3x more). The Cyan Emerald
/// Challenge drops a blue light bulb the same way (<see cref="EmeraldChallengeVfx"/>).</item>
/// <item>Forms: Slal spins Paper Mario style, turns white and morphs into the Form's icon, holds it in color, then all backwards
/// (scenes/fx/form_shift.tscn, played by SlalFormShiftSingleton).</item>
/// </list>
/// </summary>
public static class SlalVfx
{
    private static string FxScene(string name) => Path.Join(MainFile.ResPath, "scenes", "fx", name + ".tscn");

    /// <summary>Time the falling gags take to reach the head (falling_gag.gd's fall_time).</summary>
    public const float GagFallTime = 0.42f;

    /// <summary>Time Elaborate Flourish's whirl lasts (whirl.gd's duration).</summary>
    public const float WhirlTime = 0.75f;

    /// <summary>Time the Form shapeshift lasts (form_shift.gd's DURATION).</summary>
    public const float FormShiftTime = 1.91f;

    /// <summary>
    /// When the Form card resolves during the shapeshift: a bit after he starts spinning back
    /// (form_shift.gd: DURATION - SPIN_STOP, 1.21).
    /// </summary>
    public const float FormShiftResolveTime = 1.3f;

    private static readonly StringName FormShiftMeta = "slal_form_shift";

    /// <summary>How far above the top of the screen the gags start.</summary>
    private const float AboveScreen = 150f;

    public enum Gag
    {
        Anvil,
        FlowerPot,
        /// <summary>The Cyan Emerald Challenge's blue light bulb (it squashes only when told to, see <see cref="SquashUnder"/>).</summary>
        LightBulb,
    }

    private static (NCreatureVisuals Visuals, Rect2 Bounds)? Locate(Creature creature)
    {
        if (TestMode.IsOn) return null;
        var visuals = creature.GetCreatureNode()?.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals)) return null;
        return (visuals, new Rect2(visuals.Bounds.Position, visuals.Bounds.Size));
    }

    private static Node2D Spawn(NCreatureVisuals visuals, string scene)
    {
        var node = GD.Load<PackedScene>(FxScene(scene)).Instantiate<Node2D>();
        visuals.AddChild(node);
        return node;
    }

    /// <summary>Elaborate Flourish: Slal spins like a top. Returns false if nothing was shown.</summary>
    public static bool PlayWhirl(Creature creature)
    {
        if (Locate(creature) is not { } located) return false;
        var (visuals, bounds) = located;
        Spawn(visuals, "whirl").Call("play", bounds.GetCenter(), bounds.Size);
        return true;
    }

    /// <summary>
    /// Anvil Gag / Funny Gag: the object falls from above the screen onto the target's head.
    /// Returns false if nothing was shown (then there's nothing to wait for).
    /// </summary>
    public static bool PlayFallingGag(Creature target, Gag gag) => SpawnFallingGag(target, gag, squashOnLand: true) != null;

    /// <summary>
    /// The object falls from above the screen onto the target's head. With <paramref name="squashOnLand"/> false, the
    /// target is only squashed (and left flatter) by a later <see cref="SquashUnder"/>. Null if nothing was shown.
    /// </summary>
    public static Node2D? SpawnFallingGag(Creature target, Gag gag, bool squashOnLand)
    {
        if (Locate(target) is not { } located) return null;
        var (visuals, bounds) = located;
        var head = ShionVfx.HeadTop(bounds, target.IsPlayer);

        // Starts just above the top of the screen, whatever the creature's size or scale
        var screenTop = visuals.GetCanvasTransform().AffineInverse() * visuals.GetViewportRect().Position;
        var start = visuals.ToLocal(new Vector2(visuals.ToGlobal(head).X, screenTop.Y - AboveScreen));
        var fallHeight = Mathf.Max(head.Y - start.Y, 300f);

        var kind = gag switch
        {
            Gag.Anvil => "anvil",
            Gag.LightBulb => "light_bulb",
            _ => "flower_pot",
        };
        var node = Spawn(visuals, "falling_gag");
        node.Call("play", kind, head, fallHeight, squashOnLand);
        return node;
    }

    /// <summary>Squashes the creature a gag spawned with squashOnLand = false landed on (Funny Gag's lasting flattening).</summary>
    public static void SquashUnder(Node2D? gag)
    {
        if (gag != null && GodotObject.IsInstanceValid(gag)) gag.Call("squash_now");
    }

    /// <summary>
    /// Slal plays a Form: he spins and turns into the Form's <paramref name="icon"/> for a moment (just spins white
    /// without one).
    /// Ends any shapeshift still going on first. Returns false if nothing was shown (then there's nothing to wait for).
    /// </summary>
    public static bool PlayFormShift(Creature creature, Texture2D? icon)
    {
        if (Locate(creature) is not { } located) return false;
        var (visuals, bounds) = located;
        if (FindFormShift(visuals) is { } previous) previous.Call("finish_now");
        var node = Spawn(visuals, "form_shift");
        node.Call("play", bounds.GetCenter(), bounds.Size);
        if (icon != null) node.Call("set_icon", icon);
        return true;
    }

    private static Node? FindFormShift(NCreatureVisuals visuals)
    {
        Node? found = null;
        foreach (var child in visuals.GetChildren())
        {
            if (child.HasMeta(FormShiftMeta) && !child.IsQueuedForDeletion()) found = child;
        }
        return found;
    }
}
