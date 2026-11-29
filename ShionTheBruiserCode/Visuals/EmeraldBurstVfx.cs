using System.Runtime.CompilerServices;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// The Emerald Powers' visual effects (<see cref="Cards.EmeraldPowerCard"/>):
/// <list type="bullet">
/// <item>Extra: while its copies play (in reverse), the game runs at 2x speed, the screen turns black and white and a
/// VCR "backwards play" arrow blinks top right.</item>
/// <item>Slow: enemies animate at 0.8x and the player at 1.3x until the start of the player's next turn.</item>
/// <item>Bullet: explosions burst around every enemy before they're Stunned.</item>
/// <item>Water: the bubble shield sound, one little bubble orbiting the player per Power replayed; before each replay one
/// bubble flies into the copy and pops (images/ui/bubble_shield.png, from the Sonic 3 shields sheet).</item>
/// <item>Ivy: green, see-through Phantasmal Gardeners rise from below the screen under each enemy and gnaw at their
/// feet, nudging them left and right, until the end of the turn (while Ivy's Burst lasts).</item>
/// <item>Vision: the player's PowerUp animation (Cast if it has none) while they sway left and right, faster and faster,
/// leaving afterimages, then settle (~1.5s).</item>
/// <item>Avatar: for each Replay of the chosen card, a double of the player walks in from the left and does the card's
/// animation instead of the player (<see cref="AvatarDoubleAnimPatch"/>); after the last one they all leave in a
/// Valkyr-style flash.</item>
/// </list>
/// Visual only: no RNG from the run, no game state. The waits the cards add (<c>Cmd.CustomScaledWait</c>) don't depend
/// on whether anything could be shown, so every client waits the same way.
/// </summary>
public static class EmeraldBurstVfx
{
    private static string FxScene(string name) => Path.Join(MainFile.ResPath, "scenes", "fx", name + ".tscn");
    private static string Sfx(string name) => Path.Join(MainFile.ResPath, "audio", "sfx", name);

    /// <summary>Screen space layer over the whole run (see <see cref="ShionVfx"/>).</summary>
    private static Control? ScreenLayer => TestMode.IsOn ? null : NGame.Instance?.CurrentRunNode?.GlobalUi;

    private static NCreatureVisuals? VisualsOf(Creature creature)
    {
        if (TestMode.IsOn) return null;
        var visuals = creature.GetCreatureNode()?.Visuals;
        return visuals != null && GodotObject.IsInstanceValid(visuals) && visuals.IsInsideTree() ? visuals : null;
    }

    private static Rect2? GlobalBounds(Creature creature) => VisualsOf(creature)?.Bounds.GetGlobalRect();

    /// <summary>The visible area in <paramref name="node"/>'s global coordinates.</summary>
    private static Rect2 ScreenRect(CanvasItem node) => node.GetCanvasTransform().AffineInverse() * node.GetViewportRect();

    /// <summary>A position on screen (canvas) converted to <paramref name="node"/>'s global coordinates.</summary>
    private static Vector2 FromScreen(CanvasItem node, Vector2 screen) => node.GetCanvasTransform().AffineInverse() * screen;

    private static Vector2 ToScreen(CanvasItem node, Vector2 local) => node.GetGlobalTransformWithCanvas() * local;

    private static void PlaySfx(string path)
    {
        if (!TestMode.IsOn && ResourceLoader.Exists(path)) SfxCmd.Play(path);
    }

    private static void Safely(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Emerald Power visuals ({what}) failed: {e}");
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Extra: rewind
    // ═════════════════════════════════════════════════════════════════════════

    public const float RewindTimeScale = 2f;

    /// <summary>
    /// The whole screen in black and white (same tone as grayscale.gdshader). Built in code rather than loaded from the
    /// pck: a missing shader would leave the full screen ColorRect drawing plain white over everything.
    /// </summary>
    private const string ScreenGrayscaleShaderCode = """
        shader_type canvas_item;
        uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
        uniform float amount : hint_range(0.0, 1.0) = 1.0;
        void fragment() {
            vec3 c = textureLod(screen_texture, SCREEN_UV, 0.0).rgb;
            float gray = dot(c, vec3(0.299, 0.587, 0.114));
            gray = clamp((gray - 0.5) * 1.15 + 0.5, 0.0, 1.0);
            COLOR = vec4(mix(c, vec3(gray), amount), 1.0);
        }
        """;

    private static Shader? _screenGrayscaleShader;

    private static int _rewinds;
    private static Control? _rewindOverlay;

    /// <summary>What the game's hit stop multiplies its time scale by (<see cref="RewindHitStopPatch"/>).</summary>
    public static float TimeScaleMultiplier => _rewindOverlay != null ? RewindTimeScale : 1f;

    /// <summary>Starts the rewind look and the 2x speed. Always pair with <see cref="EndRewind"/> (in a finally).</summary>
    public static void BeginRewind()
    {
        if (_rewinds++ > 0) return;
        Safely("rewind", ShowRewindOverlay);
    }

    public static void EndRewind()
    {
        if (_rewinds <= 0) return;
        if (--_rewinds > 0) return;
        Safely("rewind end", HideRewindOverlay);
    }

    private static void ShowRewindOverlay()
    {
        if (ScreenLayer is not { } layer) return;

        var root = new Control { Name = "EmeraldRewind", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var material = new ShaderMaterial { Shader = _screenGrayscaleShader ??= new Shader { Code = ScreenGrayscaleShaderCode } };
        material.SetShaderParameter("amount", 0f);
        var grayscale = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        grayscale.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(grayscale);
        root.AddChild(CreateRewindArrow());
        layer.AddChild(root);

        // Only speed the game up once the overlay exists: freeing it (leaving the run mid-effect) puts the speed back
        _rewindOverlay = root;
        Engine.TimeScale = RewindTimeScale;
        root.TreeExiting += () =>
        {
            if (_rewindOverlay != root) return;
            _rewindOverlay = null;
            _rewinds = 0;
            Engine.TimeScale = 1.0;
        };

        var fade = root.CreateTween().SetIgnoreTimeScale();
        fade.TweenMethod(Callable.From<float>(a => material.SetShaderParameter("amount", a)), 0f, 1f, 0.2f);
    }

    private static void HideRewindOverlay()
    {
        var root = _rewindOverlay;
        _rewindOverlay = null;
        Engine.TimeScale = 1.0;
        if (root == null || !GodotObject.IsInstanceValid(root)) return;

        var material = root.GetChildOrNull<ColorRect>(0)?.Material as ShaderMaterial;
        var fade = root.CreateTween().SetIgnoreTimeScale();
        if (material != null)
        {
            fade.TweenMethod(Callable.From<float>(a => material.SetShaderParameter("amount", a)), 1f, 0f, 0.2f);
        }
        fade.TweenCallback(Callable.From(root.QueueFree));
    }

    /// <summary>VCR on-screen display: a white "◀" (backwards play) blinking in the top right corner.</summary>
    private static Control CreateRewindArrow()
    {
        const float width = 54f;
        const float height = 60f;
        var holder = new Control
        {
            Name = "BackwardsPlay",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = 1f,
            AnchorRight = 1f,
            OffsetLeft = -width - 70f,
            OffsetRight = -70f,
            OffsetTop = 50f,
            OffsetBottom = 50f + height,
        };
        Vector2[] arrow = [new(0f, height * 0.5f), new(width, 0f), new(width, height)];
        holder.AddChild(new Polygon2D { Polygon = arrow, Color = new Color(0f, 0f, 0f, 0.6f), Position = new Vector2(5f, 5f) });
        holder.AddChild(new Polygon2D { Polygon = arrow, Color = new Color(0.97f, 0.97f, 0.97f) });

        // On, off, on... in real time, whatever the game speed
        var blink = holder.CreateTween().SetLoops().SetIgnoreTimeScale();
        blink.TweenInterval(0.55);
        blink.TweenCallback(Callable.From(() => holder.Modulate = new Color(1f, 1f, 1f, 0f)));
        blink.TweenInterval(0.3);
        blink.TweenCallback(Callable.From(() => holder.Modulate = Colors.White));
        return holder;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Slow: enemies 0.8x, player 1.3x
    // ═════════════════════════════════════════════════════════════════════════

    public const float SlowEnemySpeed = 0.8f;
    public const float SlowPlayerSpeed = 1.3f;
    private const string SlowKey = "emerald_slow";

    /// <summary>Until the start of <paramref name="owner"/>'s next turn (or the end of the fight).</summary>
    public static void StartSlow(Creature owner)
    {
        if (TestMode.IsOn || owner.CombatState is not { } combatState) return;
        var round = combatState.RoundNumber;
        var speeds = new List<(NCreature Node, float Speed)>();
        foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive))
        {
            if (enemy.GetCreatureNode() is { } node) speeds.Add((node, SlowEnemySpeed));
        }
        if (owner.GetCreatureNode() is { } ownerNode) speeds.Add((ownerNode, SlowPlayerSpeed));
        foreach (var (node, speed) in speeds) CreatureLook.SetSpeed(node, SlowKey, speed);

        var manager = CombatManager.Instance;
        void Stop()
        {
            manager.StateTracker.CombatStateChanged -= OnStateChanged;
            manager.CombatEnded -= OnCombatEnded;
            foreach (var (node, _) in speeds) CreatureLook.SetSpeed(node, SlowKey, null);
        }
        void OnStateChanged(CombatState state)
        {
            if (owner.IsDead || (state.RoundNumber > round && state.CurrentSide == owner.Side)) Stop();
        }
        void OnCombatEnded(CombatRoom _) => Stop();
        manager.StateTracker.CombatStateChanged += OnStateChanged;
        manager.CombatEnded += OnCombatEnded;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Bullet: explosions around the enemies
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>How long the card waits for the explosions before Stunning (fast / normal mode).</summary>
    public const float BarrageFastTime = 0.45f;
    public const float BarrageStandardTime = 0.85f;
    private const int BarrageWaves = 5;
    private const int ExplosionsPerEnemyPerWave = 2;
    private const string ExplosionSfx = "event:/sfx/enemy/enemy_attacks/spiny_toad/spiny_toad_explode";

    public static void PlayBulletBarrage(IReadOnlyList<Creature> enemies) => Safely("bullet", () =>
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        var total = EnergyBlast.ScaledTime(BarrageFastTime, BarrageStandardTime);
        if (total <= 0f) return;
        var rects = enemies.Where(e => e.IsAlive).Select(GlobalBounds).OfType<Rect2>().ToList();
        if (rects.Count == 0) return;

        var tree = container.GetTree();
        for (var wave = 0; wave < BarrageWaves; wave++)
        {
            var last = wave == BarrageWaves - 1;
            tree.CreateTimer(total * wave / BarrageWaves).Timeout += () =>
            {
                if (!GodotObject.IsInstanceValid(container)) return;
                foreach (var rect in rects)
                {
                    for (var i = 0; i < ExplosionsPerEnemyPerWave; i++) Explode(container, rect);
                }
                PlaySfx(ExplosionSfx);
                NGame.Instance?.ScreenShake(last ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short);
            };
        }
    });

    private static void Explode(Node container, Rect2 around)
    {
        // Anywhere around the enemy's body, from its waist down to a bit below its feet (the fire rises from there)
        var at = new Vector2(
            (float)GD.RandRange(around.Position.X - 40f, around.End.X + 40f),
            (float)GD.RandRange(around.Position.Y + around.Size.Y * 0.3f, around.End.Y + 20f));
        if (NFireBurstVfx.Create(at, (float)GD.RandRange(0.35, 0.6)) is not { } burst) return;
        container.AddChildSafely(burst);
        burst.GlobalPosition = at;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Water: orbiting bubbles, inhaled by each replayed Power
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly string BubblePath = "ui/bubble_shield.png".ImagePath();
    private static readonly string BubbleShieldSfx = Sfx("bubble_shield_noise.mp3");
    private static readonly string BubbleInhaleSfx = Sfx("bubble_inhale.mp3");

    /// <summary>bubble_shield.png: 5 frames of 72x48. 0-1 the bubble, 2-3 squashing, 4 bursting.</summary>
    private const int BubbleFrames = 5;
    private const float BubbleScale = 0.9f;
    /// <summary>Orbit speed, in turns per second.</summary>
    private const float OrbitSpeed = 0.55f;

    /// <summary>Waits of the Water card (fast / normal): after the bubbles appear, and before each replay.</summary>
    public const float BubblesAppearFastTime = 0.3f;
    public const float BubblesAppearStandardTime = 0.6f;
    public const float InhaleFastTime = 0.2f;
    public const float InhaleStandardTime = 0.4f;

    /// <summary>The bubbles orbiting a player (in screen space, so they can fly over the cards in hand).</summary>
    public sealed class BubbleOrbit
    {
        public required Node2D Root;
        public required Creature Owner;
        public readonly List<Sprite2D> Bubbles = [];
    }

    /// <summary>One bubble per Power about to be replayed, orbiting the player, with the bubble shield sound.</summary>
    public static BubbleOrbit? StartBubbles(Creature owner, int count)
    {
        BubbleOrbit? orbit = null;
        Safely("water", () =>
        {
            if (count <= 0 || ScreenLayer is not { } layer || VisualsOf(owner) is null) return;
            if (!ResourceLoader.Exists(BubblePath)) return;
            var texture = GD.Load<Texture2D>(BubblePath);
            PlaySfx(BubbleShieldSfx);

            var root = new Node2D { Name = "WaterBubbles" };
            layer.AddChild(root);
            orbit = new BubbleOrbit { Root = root, Owner = owner };
            for (var i = 0; i < count; i++)
            {
                var bubble = new Sprite2D
                {
                    Texture = texture,
                    Hframes = BubbleFrames,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    Scale = Vector2.Zero,
                };
                root.AddChild(bubble);
                orbit.Bubbles.Add(bubble);
                // Pop in one after the other
                bubble.CreateTween().TweenProperty(bubble, "scale", Vector2.One * BubbleScale, 0.25)
                    .SetDelay(0.05 * i).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }

            var tree = root.GetTree();
            var time = 0f;
            var current = orbit;
            void Tick()
            {
                if (!GodotObject.IsInstanceValid(root))
                {
                    tree.ProcessFrame -= Tick;
                    return;
                }
                time += (float)root.GetProcessDeltaTime();
                if (VisualsOf(current.Owner) is not { } visuals) return;
                var bounds = visuals.Bounds;
                var center = FromScreen(root, ToScreen(bounds, bounds.Size * 0.5f));
                var width = (FromScreen(root, ToScreen(bounds, bounds.Size)) - FromScreen(root, ToScreen(bounds, Vector2.Zero))).X;
                var radius = new Vector2(Mathf.Max(90f, width * 0.6f), Mathf.Max(30f, width * 0.22f));
                var n = current.Bubbles.Count;
                for (var i = 0; i < n; i++)
                {
                    var bubble = current.Bubbles[i];
                    if (!GodotObject.IsInstanceValid(bubble)) continue;
                    var angle = time * Mathf.Tau * OrbitSpeed + i * Mathf.Tau / n;
                    var depth = Mathf.Sin(angle); // -1 behind the player, 1 in front
                    bubble.GlobalPosition = center + new Vector2(Mathf.Cos(angle) * radius.X, depth * radius.Y);
                    bubble.ZIndex = depth < 0 ? -1 : 0;
                    bubble.Modulate = new Color(1f, 1f, 1f, 0.65f + 0.35f * (depth + 1f) * 0.5f);
                    bubble.Frame = (int)(time * 8f + i) % 2;
                }
            }
            tree.ProcessFrame += Tick;
        });
        return orbit;
    }

    /// <summary>
    /// A bubble leaves the orbit, flies into <paramref name="card"/> (in hand) and pops there, "inhaled".
    /// The card waits <see cref="InhaleFastTime"/> / <see cref="InhaleStandardTime"/> for it.
    /// </summary>
    public static void InhaleBubble(BubbleOrbit? orbit, CardModel card) => Safely("water inhale", () =>
    {
        if (orbit == null || !GodotObject.IsInstanceValid(orbit.Root) || orbit.Bubbles.Count == 0) return;
        var bubble = orbit.Bubbles[^1];
        orbit.Bubbles.RemoveAt(orbit.Bubbles.Count - 1);
        if (!GodotObject.IsInstanceValid(bubble)) return;

        // Out of the orbit: its own node, so the orbit stops moving it
        var from = bubble.GlobalPosition;
        orbit.Root.RemoveChild(bubble);
        if (ScreenLayer is not { } layer)
        {
            bubble.QueueFree();
            return;
        }
        layer.AddChild(bubble);
        bubble.GlobalPosition = from;
        bubble.ZIndex = 1;
        bubble.Modulate = Colors.White;
        PlaySfx(BubbleInhaleSfx);

        var flight = Math.Max(0.08f, EnergyBlast.ScaledTime(InhaleFastTime, InhaleStandardTime) * 0.7f);
        var tween = bubble.CreateTween();
        // Follows the card while it moves into the hand
        tween.TweenMethod(Callable.From<float>(k =>
        {
            if (!GodotObject.IsInstanceValid(bubble)) return;
            var to = from;
            if (NCard.FindOnTable(card) is { } node && GodotObject.IsInstanceValid(node))
            {
                to = FromScreen(bubble, ToScreen(node, Vector2.Zero));
            }
            // A little arc upwards on the way
            var arc = new Vector2(0f, -Mathf.Sin(k * Mathf.Pi) * 60f);
            bubble.GlobalPosition = from.Lerp(to, k) + arc;
            bubble.Scale = Vector2.One * BubbleScale * (1f - 0.35f * k);
        }), 0f, 1f, flight).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => Pop(bubble)));
    });

    /// <summary>Squashes, bursts and fades.</summary>
    private static void Pop(Sprite2D bubble)
    {
        if (!GodotObject.IsInstanceValid(bubble)) return;
        var tween = bubble.CreateTween();
        foreach (var frame in new[] { 2, 3, 4 })
        {
            tween.TweenCallback(Callable.From(() => bubble.Frame = frame));
            tween.TweenInterval(0.05);
        }
        tween.TweenProperty(bubble, "scale", bubble.Scale * 1.6f, 0.15);
        tween.Parallel().TweenProperty(bubble, "modulate:a", 0f, 0.15);
        tween.TweenCallback(Callable.From(bubble.QueueFree));
    }

    /// <summary>Removes the bubbles left (the effect was cut short).</summary>
    public static void EndBubbles(BubbleOrbit? orbit)
    {
        if (orbit == null || !GodotObject.IsInstanceValid(orbit.Root)) return;
        var root = orbit.Root;
        var tween = root.CreateTween();
        tween.TweenProperty(root, "modulate:a", 0f, 0.2);
        tween.TweenCallback(Callable.From(root.QueueFree));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Ivy: Phantasmal Gardeners gnawing at the enemies' feet
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly Color PhantasmalGreen = new(0.35f, 1f, 0.45f, 0.75f);
    private const float GardenerRiseTime = 0.55f;
    private const float GardenerSinkTime = 0.4f;
    private const float NudgeDistance = 18f;

    /// <summary>The gardeners of each player whose Ivy Burst is active.</summary>
    private static readonly ConditionalWeakTable<Creature, Node2D> Gardeners = new();

    /// <summary>Lasts while <paramref name="owner"/> has <see cref="EmeraldIvyBurst"/> (until the end of their turn).</summary>
    public static void StartIvyGardeners(Creature owner) => Safely("ivy", () =>
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        if (owner.CombatState is not { } combatState) return;
        if (Gardeners.TryGetValue(owner, out var existing) && GodotObject.IsInstanceValid(existing)) return;

        var holder = new Node2D { Name = "IvyGardeners" };
        container.AddChild(holder);
        Gardeners.AddOrUpdate(owner, holder);
        var screen = ScreenRect(holder);
        var model = ModelDb.Monster<PhantasmalGardener>();

        var gardeners = new List<(NCreatureVisuals Node, float HiddenY)>();
        var index = 0;
        foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive))
        {
            if (GlobalBounds(enemy) is not { } rect) continue;
            var gardener = model.CreateVisuals();
            holder.AddChild(gardener);
            SetUpGardener(gardener, index);

            // The visuals' origin is at the feet: the head's top is Bounds.Position.Y above it
            var height = Mathf.Max(80f, -gardener.Bounds.Position.Y * gardener.Scale.Y);
            var restY = rect.End.Y - rect.Size.Y * 0.1f + height;
            var hiddenY = screen.End.Y + height + 30f;
            gardener.GlobalPosition = new Vector2(rect.GetCenter().X, hiddenY);
            var rise = gardener.CreateTween();
            rise.TweenInterval(0.08 * index);
            rise.TweenProperty(gardener, "global_position:y", restY, GardenerRiseTime)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            gardeners.Add((gardener, hiddenY));
            Gnaw(gardener, enemy, index, bite: 0);
            index++;
        }

        var manager = CombatManager.Instance;
        var stopped = false;
        void Unsubscribe()
        {
            manager.StateTracker.CombatStateChanged -= OnStateChanged;
            manager.CombatEnded -= OnCombatEnded;
        }
        void Stop()
        {
            if (stopped) return;
            stopped = true;
            Unsubscribe();
            if (!GodotObject.IsInstanceValid(holder)) return;
            holder.SetMeta("stopped", true);
            var sink = holder.CreateTween().SetParallel();
            foreach (var (node, hiddenY) in gardeners)
            {
                if (!GodotObject.IsInstanceValid(node)) continue;
                sink.TweenProperty(node, "global_position:y", hiddenY, GardenerSinkTime)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            }
            sink.Chain().TweenCallback(Callable.From(holder.QueueFree));
        }
        void OnStateChanged(CombatState _)
        {
            if (owner.IsDead || !owner.HasPower<EmeraldIvyBurst>()) Stop();
        }
        void OnCombatEnded(CombatRoom _) => Stop();
        manager.StateTracker.CombatStateChanged += OnStateChanged;
        manager.CombatEnded += OnCombatEnded;
        holder.TreeExiting += () =>
        {
            stopped = true;
            Unsubscribe();
        };
    });

    private static void SetUpGardener(NCreatureVisuals gardener, int index)
    {
        gardener.Modulate = PhantasmalGreen;
        if (gardener.SpineBody is not { } spine || spine.GetSkeleton() is not { } skeleton) return;
        // Their own skins (the monster picks them from its slot, which these don't have)
        var skin = spine.NewSkin("custom-skin");
        skin.AddSkin(skeleton.GetData().FindSkin(index % 2 == 0 ? "tall" : "short"));
        skeleton.SetSkin(skin);
        skeleton.SetSlotsToSetupPose();
        spine.GetAnimationState().SetAnimation("idle_loop");
    }

    /// <summary>Every second or so: a bite, and the enemy is nudged left or right.</summary>
    private static void Gnaw(NCreatureVisuals gardener, Creature enemy, int index, int bite)
    {
        var delay = (bite == 0 ? GardenerRiseTime + 0.1f : 0f) + (float)GD.RandRange(0.7, 1.3);
        gardener.GetTree().CreateTimer(delay).Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(gardener) || gardener.GetParent() is not { } holder) return;
            if (holder.HasMeta("stopped")) return;
            if (gardener.SpineBody is { } spine)
            {
                var state = spine.GetAnimationState();
                state.SetAnimation("attack", false);
                state.AddAnimation("idle_loop");
            }
            if (enemy.IsAlive && VisualsOf(enemy) is { } visuals)
            {
                // Left, right, left... (neighbours start on opposite sides)
                var side = (index + bite) % 2 == 0 ? 1f : -1f;
                var nudge = visuals.CreateTween();
                nudge.TweenInterval(0.15);
                nudge.TweenProperty(visuals, "position:x", side * NudgeDistance, 0.08).AsRelative()
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                nudge.TweenProperty(visuals, "position:x", -side * NudgeDistance, 0.25).AsRelative()
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
            Gnaw(gardener, enemy, index, bite + 1);
        };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Vision: swaying faster and faster, leaving afterimages
    // ═════════════════════════════════════════════════════════════════════════

    public const float VisionFastTime = 0.8f;
    public const float VisionStandardTime = 1.5f;
    private static readonly Color VisionColor = new(0.75f, 0.4f, 1f);
    private const float SwayDistance = 55f;
    private const int Sways = 12;

    /// <summary>PowerUp (or Cast) animation and the sway; waits for it.</summary>
    public static async Task PlayVision(Creature owner)
    {
        await CreatureCmd.TriggerAnim(owner, HasPowerUpAnimation(owner) ? "PowerUp" : "Cast", 0f);
        Safely("vision", () => Sway(owner));
        await Cmd.CustomScaledWait(VisionFastTime, VisionStandardTime);
    }

    /// <summary>Spine characters all have one (it falls back to their cast); others need a "PowerUp" animation.</summary>
    private static bool HasPowerUpAnimation(Creature creature)
    {
        if (creature.GetCreatureNode() is not { } node || !GodotObject.IsInstanceValid(node)) return false;
        if (node.HasSpineAnimation) return true;
        foreach (var name in new[] { "PowerUp", "powerup", "power_up" })
        {
            if (FindDescendant<AnimationPlayer>(node, p => p.HasAnimation(name)) != null) return true;
            if (FindDescendant<AnimatedSprite2D>(node, s => s.SpriteFrames?.HasAnimation(name) == true) != null) return true;
        }
        return false;
    }

    private static T? FindDescendant<T>(Node root, Func<T, bool> match) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T t && match(t)) return t;
            if (FindDescendant(child, match) is { } found) return found;
        }
        return null;
    }

    private static void Sway(Creature owner)
    {
        if (VisualsOf(owner) is not { } visuals) return;
        var total = EnergyBlast.ScaledTime(VisionFastTime, VisionStandardTime);
        if (total <= 0f) return;

        var afterimage = GD.Load<PackedScene>(FxScene("afterimage")).Instantiate<Node2D>();
        visuals.AddChild(afterimage);
        visuals.MoveChild(afterimage, 0);
        afterimage.Call("set_style", VisionColor);
        afterimage.Call("set_facing", 1f);
        afterimage.Call("set_body", visuals.GetCurrentBody());
        afterimage.Call("set_active", true);

        // Half swings, each shorter than the last: 85% of the sway time, the rest to settle
        const float shrink = 0.85f;
        var sum = (1f - Mathf.Pow(shrink, Sways)) / (1f - shrink);
        var first = total * 0.85f / sum;
        var home = visuals.Position;
        var tween = visuals.CreateTween();
        var duration = first;
        for (var i = 0; i < Sways; i++)
        {
            var side = i % 2 == 0 ? -1f : 1f;
            tween.TweenProperty(visuals, "position:x", home.X + side * SwayDistance, duration)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            duration *= shrink;
        }
        tween.TweenProperty(visuals, "position:x", home.X, total * 0.15f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(afterimage)) return;
            afterimage.Call("set_active", false);
            // Its last afterimages fade out first
            afterimage.GetTree().CreateTimer(0.5).Timeout += () =>
            {
                if (GodotObject.IsInstanceValid(afterimage)) afterimage.QueueFree();
            };
        }));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Avatar: doubles doing the replays
    // ═════════════════════════════════════════════════════════════════════════

    public const float DoubleWalkFastTime = 0.25f;
    public const float DoubleWalkStandardTime = 0.45f;
    private static readonly Color DoubleTint = new(0.8f, 0.9f, 1.15f, 0.92f);
    private static readonly Color AvatarColor = new(0.3f, 0.6f, 1f);

    /// <summary>Triggers the player keeps for themselves while a double animates the card.</summary>
    private static readonly HashSet<string> OwnTriggers = ["Hit", "Dead", "Revive", "Idle", "Relaxed"];

    private sealed class AvatarState
    {
        /// <summary>Set by the Avatar Burst's hooks (game logic, the same on every client).</summary>
        public bool Redirecting;
        public NCreatureVisuals? Current;
        public CreatureAnimator? CurrentAnimator;
        public readonly List<NCreatureVisuals> Doubles = [];
    }

    private static readonly ConditionalWeakTable<Creature, AvatarState> Avatars = new();

    /// <summary>
    /// Before Replay <paramref name="index"/> of an Avatar card: a double walks in, and the player's animations go to it
    /// until <see cref="EndAvatarReplay"/>. Waits for its walk.
    /// </summary>
    public static async Task EnterAvatarDouble(Creature owner, int index)
    {
        var state = Avatars.GetOrCreateValue(owner);
        state.Redirecting = true;
        state.Current = null;
        state.CurrentAnimator = null;
        Safely("avatar", () => SpawnDouble(owner, index, state));
        await Cmd.CustomScaledWait(DoubleWalkFastTime, DoubleWalkStandardTime);
    }

    /// <summary>After each Replay: the player animates again.</summary>
    public static void EndAvatarReplay(Creature owner)
    {
        if (!Avatars.TryGetValue(owner, out var state)) return;
        state.Redirecting = false;
        state.Current = null;
        state.CurrentAnimator = null;
    }

    /// <summary>After the last Replay: every double leaves in a flash.</summary>
    public static void LeaveAvatarDoubles(Creature owner)
    {
        if (!Avatars.TryGetValue(owner, out var state)) return;
        EndAvatarReplay(owner);
        var delay = 0.0;
        foreach (var node in state.Doubles)
        {
            if (!GodotObject.IsInstanceValid(node)) continue;
            node.GetTree().CreateTimer(delay).Timeout += () => Safely("avatar leave", () => TeleportOut(node));
            delay += 0.06;
        }
        state.Doubles.Clear();
    }

    public static bool IsRedirecting(Creature creature, string trigger) =>
        creature.IsPlayer && !OwnTriggers.Contains(trigger) && Avatars.TryGetValue(creature, out var state) && state.Redirecting;

    /// <summary>
    /// <see cref="CreatureCmd.TriggerAnim"/> for a player whose double is doing the card: same sound and same wait, but
    /// the animation plays on the double.
    /// </summary>
    public static async Task AnimateDouble(Creature creature, string trigger, float waitTime)
    {
        if (creature.GetCreatureNode() == null || creature.IsDead) return;
        var character = creature.Player!.Character;
        switch (trigger)
        {
            case "Attack":
                SfxCmd.Play(character.AttackSfx);
                break;
            case "Cast":
                SfxCmd.Play(character.CastSfx);
                break;
            case "PowerUp":
                SfxCmd.Play(character.PowerUpSfx);
                break;
        }
        if (Avatars.TryGetValue(creature, out var state) && state.Current is { } node && GodotObject.IsInstanceValid(node))
        {
            var animator = state.CurrentAnimator;
            Safely("avatar anim", () =>
            {
                if (animator != null) animator.SetTrigger(trigger);
                else CustomAnimation.PlayCustomAnimation(node, trigger, trigger.ToLowerInvariant());
            });
        }
        await Cmd.CustomScaledWait(Mathf.Min(waitTime * 0.5f, 0.25f), waitTime);
    }

    private static void SpawnDouble(Creature owner, int index, AvatarState state)
    {
        if (owner.Player is not { } player || VisualsOf(owner) is not { } playerVisuals) return;
        if (NCombatRoom.Instance?.BackCombatVfxContainer is not { } container) return;

        var node = player.Character.CreateVisuals();
        node.Name = $"AvatarDouble{index}";
        container.AddChild(node);
        node.Modulate = DoubleTint;
        node.Scale = playerVisuals.GlobalScale;
        var animator = node.SpineBody is { } spine ? player.Character.GenerateAnimator(spine, owner) : null;
        state.Current = node;
        state.CurrentAnimator = animator;
        state.Doubles.Add(node);

        // Alternating in front of and behind the player, further each time
        var width = playerVisuals.Bounds.Size.X * playerVisuals.GlobalScale.X;
        var rank = (index + 1) / 2;
        var side = index % 2 == 1 ? 1f : -1f;
        var target = playerVisuals.GlobalPosition + new Vector2(side * rank * Mathf.Max(90f, width * 0.7f), -12f * rank);
        var start = new Vector2(ScreenRect(node).Position.X - Mathf.Max(150f, width), target.Y);
        node.GlobalPosition = start;

        var walk = EnergyBlast.ScaledTime(DoubleWalkFastTime, DoubleWalkStandardTime);
        if (walk <= 0f)
        {
            node.GlobalPosition = target;
            return;
        }
        var tween = node.CreateTween();
        tween.TweenProperty(node, "global_position", target, walk).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        // Steps: a little rocking while walking
        var steps = node.CreateTween();
        var step = walk / 6f;
        for (var i = 0; i < 6; i++)
        {
            steps.TweenProperty(node, "rotation", i % 2 == 0 ? 0.06f : -0.06f, step);
        }
        steps.TweenProperty(node, "rotation", 0f, step);
    }

    /// <summary>The Valkyrs' instant transmission: a beam, and the double snaps into a thin bright line.</summary>
    private static void TeleportOut(NCreatureVisuals node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.GetParent() is not { } parent) return;
        var rect = node.Bounds.GetGlobalRect();
        var beamHeight = rect.Size.Y * 2.2f;
        var beam = new ColorRect
        {
            Color = new Color(AvatarColor.R, AvatarColor.G, AvatarColor.B, 0.9f),
            Size = new Vector2(12f, beamHeight),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        parent.AddChild(beam);
        beam.GlobalPosition = new Vector2(rect.GetCenter().X - 6f, rect.GetCenter().Y - beamHeight * 0.5f);
        var beamTween = beam.CreateTween().SetParallel();
        beamTween.TweenProperty(beam, "size:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "position:x", beam.Position.X + 6f, 0.22);
        beamTween.TweenProperty(beam, "modulate:a", 0f, 0.22);
        beamTween.Chain().TweenCallback(Callable.From(beam.QueueFree));

        var scale = node.Scale;
        var tween = node.CreateTween().SetParallel();
        tween.TweenProperty(node, "scale", new Vector2(scale.X * 0.04f, scale.Y * 1.5f), 0.12)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(node, "modulate", new Color(4f, 4f, 4f, 0f), 0.12);
        tween.Chain().TweenInterval(0.1);
        tween.Chain().TweenCallback(Callable.From(node.QueueFree));
    }
}

/// <summary>Extra's 2x speed survives the game's hit stop, which sets the engine's time scale itself.</summary>
[HarmonyPatch(typeof(NHitStop), "SetTimeScale")]
public static class RewindHitStopPatch
{
    [HarmonyPrefix]
    public static void Prefix(ref float timeScale) => timeScale *= EmeraldBurstVfx.TimeScaleMultiplier;
}

/// <summary>While an Avatar double does a Replay, the player's card animations play on it instead.</summary>
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim))]
public static class AvatarDoubleAnimPatch
{
    [HarmonyPrefix]
    public static bool Prefix(Creature creature, string triggerName, float waitTime, ref Task __result)
    {
        if (!EmeraldBurstVfx.IsRedirecting(creature, triggerName)) return true;
        __result = EmeraldBurstVfx.AnimateDouble(creature, triggerName, waitTime);
        return false;
    }
}
