using Godot;
using MegaCrit.Sts2.Core.Commands;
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
/// (scenes/fx/form_shift.tscn, played by SlalFormShiftSingleton). The buff sound plays once he has the icon's shape.</item>
/// <item>Water: same, but he keeps spinning and shifts quickly through every power's icon (scenes/fx/form_storm.tscn,
/// played by EmeraldPowerWater).</item>
/// <item>True Size: Slal slowly grows until his eyes are above the top of the screen, then snaps back to his size with an
/// elastic bounce (a Godot tween on his body, no scene).</item>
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

    /// <summary>The base game's "buff get" sound (NCreature plays it for non-silent buffs).</summary>
    private const string BuffSfx = "event:/sfx/buff";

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

    /// <summary>True Size: how long Slal takes to grow, then to snap back (with the bounce).</summary>
    public const float TrueSizeGrowTime = 1.5f;
    public const float TrueSizeShrinkTime = 0.45f;

    /// <summary>How far above the top of the screen the top of Slal's head goes (so the eyes are out of view too).</summary>
    private const float TrueSizeAboveScreen = 120f;

    /// <summary>
    /// True Size: Slal grows very, very big (eyes above the top of the screen), then shrinks back so fast he bounces a bit:
    /// slightly smaller, slightly bigger, slightly smaller, then settles. Scales his body from its feet (its origin), from
    /// whatever scale it has now (Funny Gag's flattening is kept). Returns false if nothing was shown.
    /// </summary>
    public static bool PlayTrueSize(Creature creature)
    {
        if (Locate(creature) is not { } located) return false;
        var (visuals, bounds) = located;
        if (visuals.GetCurrentBody() is not Node2D body || !GodotObject.IsInstanceValid(body)) return false;

        var rest = body.Scale;
        var feet = body.GlobalPosition.Y;
        var headTop = visuals.ToGlobal(bounds.Position).Y;
        var screenTop = (visuals.GetCanvasTransform().AffineInverse() * visuals.GetViewportRect().Position).Y;
        var height = feet - headTop;
        var factor = height > 1f ? Mathf.Clamp((feet - screenTop + TrueSizeAboveScreen) / height, 2.5f, 12f) : 5f;

        var tween = body.CreateTween();
        tween.TweenProperty(body, "scale", rest * factor, TrueSizeGrowTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        // Snaps back, overshoots, and settles in an elastic way
        tween.TweenProperty(body, "scale", rest * 0.82f, 0.14f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
        tween.TweenProperty(body, "scale", rest * 1.1f, 0.11f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(body, "scale", rest * 0.96f, 0.1f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(body, "scale", rest, 0.1f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        return true;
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
        // The Form's power is applied silently (SlalSilentFormPatch), so its buff sound plays here instead
        node.Connect("became_icon", Callable.From(() => SfxCmd.Play(BuffSfx)));
        return true;
    }

    /// <summary>
    /// Water: Slal starts spinning like his Form shapeshift, and keeps going until <see cref="EndFormStorm"/>.
    /// Ends any shapeshift still going on first. Null if nothing was shown.
    /// </summary>
    public static Node2D? StartFormStorm(Creature creature)
    {
        if (Locate(creature) is not { } located) return null;
        var (visuals, bounds) = located;
        if (FindFormShift(visuals) is { } previous) previous.Call("finish_now");
        var node = Spawn(visuals, "form_storm");
        node.Call("play", bounds.GetCenter(), bounds.Size);
        node.Connect("became_icon", Callable.From(() => SfxCmd.Play(BuffSfx)));
        return node;
    }

    /// <summary>
    /// Water: Slal, still spinning, quickly morphs into the next power's <paramref name="icon"/>.
    /// With <paramref name="buffSound"/>, the buff sound plays once he has its shape (for powers applied silently).
    /// </summary>
    public static void FormStormShift(Node2D? storm, Texture2D? icon, bool buffSound)
    {
        if (storm == null || icon == null || !GodotObject.IsInstanceValid(storm) || storm.IsQueuedForDeletion()) return;
        storm.Call("shift_to", icon, buffSound);
    }

    /// <summary>Water is done: Slal morphs back, slows down to face front and goes back to idle.</summary>
    public static void EndFormStorm(Node2D? storm)
    {
        if (storm == null || !GodotObject.IsInstanceValid(storm) || storm.IsQueuedForDeletion()) return;
        storm.Call("end");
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
