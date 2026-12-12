using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Someone taking part in the Architect finale (<see cref="StrifeFinale"/>): a player's own creature visuals, or the visuals
/// of a character who isn't in the party, spawned next to the players for the occasion. Visual only.
/// </summary>
internal sealed class FinaleActor
{
    public CharacterModel Character { get; }

    /// <summary>The party member it is (null for a spawned character).</summary>
    public Player? Player { get; }

    public NCreatureVisuals Visuals { get; }

    /// <summary>Spawned for the finale (freed at the end); otherwise a player's visuals, put back where they were.</summary>
    public bool Spawned { get; }

    /// <summary>A creature for the APIs that need one (its own; for a spawned character, the player who played the card).</summary>
    public Creature Anchor { get; }

    private readonly Vector2 _homeLocal;
    private readonly Vector2 _homeScale;

    /// <summary>Where it stands (global).</summary>
    public Vector2 Home { get; }

    private FinaleActor(CharacterModel character, Player? player, NCreatureVisuals visuals, bool spawned, Creature anchor)
    {
        Character = character;
        Player = player;
        Visuals = visuals;
        Spawned = spawned;
        Anchor = anchor;
        _homeLocal = visuals.Position;
        _homeScale = visuals.Scale;
        Home = visuals.GlobalPosition;
    }

    public bool IsValid => GodotObject.IsInstanceValid(Visuals) && Visuals.IsInsideTree();

    public Rect2 Bounds => IsValid ? Visuals.Bounds.GetGlobalRect() : new Rect2(Home, Vector2.One);

    public Vector2 Center => Bounds.GetCenter();

    /// <summary>A player's own visuals (null when they have none, e.g. dead and removed).</summary>
    public static FinaleActor? ForPlayer(Player player)
    {
        if (player.Creature.GetCreatureNode() is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return null;
        if (player.Creature.IsDead) return null;
        return new FinaleActor(player.Character, player, node.Visuals, false, player.Creature);
    }

    /// <summary>A character who isn't in the party, standing at <paramref name="at"/> (feet, global), invisible until shown.</summary>
    public static FinaleActor? Spawn(CharacterModel character, Node container, Vector2 at, Vector2 scale, Creature anchor)
    {
        NCreatureVisuals visuals;
        try { visuals = StrifeFinalePreload.Take(character) ?? character.CreateVisuals(); }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no visuals for {character.Id.Entry}: {e.Message}");
            return null;
        }
        visuals.Name = $"Finale{character.Id.Entry}";
        // Prepared ahead of time: it's in there already, and only has to be drawn in its turn
        if (visuals.GetParent() == container) container.MoveChild(visuals, -1);
        else container.AddChild(visuals);
        visuals.Bounds.MouseFilter = Control.MouseFilterEnum.Ignore;
        visuals.Scale = scale;
        visuals.GlobalPosition = at;
        visuals.Modulate = new Color(1f, 1f, 1f, 0f);
        if (visuals.SpineBody is { } spine) SafeSpine(spine, "idle_loop", loop: true);
        else CustomAnimation.PlayCustomAnimation(visuals, "Idle", "idle");
        return new FinaleActor(character, null, visuals, true, anchor);
    }

    /// <summary>Plays one of the usual triggers: "Attack", "Cast", "Hit", "Idle".</summary>
    public void Anim(string trigger)
    {
        if (!IsValid) return;
        try
        {
            if (!Spawned && Player?.Creature.GetCreatureNode() is { } node)
            {
                node.SetAnimationTrigger(trigger);
                return;
            }
            if (Visuals.SpineBody is { } spine)
            {
                var name = trigger switch { "Attack" => "attack", "Cast" => "cast", "Hit" => "hurt", _ => "idle_loop" };
                SafeSpine(spine, name, loop: trigger == "Idle");
                if (trigger != "Idle") spine.GetAnimationState().AddAnimation("idle_loop");
                return;
            }
            CustomAnimation.PlayCustomAnimation(Visuals, trigger, trigger.ToLowerInvariant());
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale anim {trigger} on {Character.Id.Entry}: {e.Message}");
        }
    }

    /// <summary>
    /// Plays an animation by its own name (Spine: "attack_heavy"; sprites: "energy"), or for a player's own creature
    /// its animator trigger (<paramref name="spriteTrigger"/>: "heavyAttack", "Energy"), then back to idle. For the ones
    /// the usual triggers don't cover.
    /// </summary>
    public void PlayNamed(string name, string? spriteTrigger = null)
    {
        if (!IsValid) return;
        try
        {
            // A player's own creature: through its animator (its trigger), so the state machine doesn't fight it
            if (!Spawned && spriteTrigger != null && Player?.Creature.GetCreatureNode() is { } node)
            {
                node.SetAnimationTrigger(spriteTrigger);
                return;
            }
            if (Visuals.SpineBody is { } spine)
            {
                if (!spine.HasAnimation(name)) name = "attack";
                SafeSpine(spine, name);
                spine.GetAnimationState().AddAnimation("idle_loop");
                return;
            }
            CustomAnimation.PlayCustomAnimation(Visuals, spriteTrigger ?? name, name);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale anim {name} on {Character.Id.Entry}: {e.Message}");
        }
    }

    /// <summary>The body node (Spine sprite or AnimatedSprite2D).</summary>
    public CanvasItem? Body => IsValid ? Visuals.GetCurrentBody() as CanvasItem : null;

    /// <summary>Sets a Spine animation, ignoring skeletons that don't have it.</summary>
    public static void SafeSpine(MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaSprite spine, string name, bool loop = false)
    {
        try
        {
            if (!spine.HasAnimation(name)) return;
            spine.GetAnimationState().SetAnimation(name, loop);
        }
        catch (Exception) { /* no such animation */ }
    }

    public Tween? MoveTo(Vector2 globalFeet, float time, Tween.TransitionType trans = Tween.TransitionType.Quad,
        Tween.EaseType ease = Tween.EaseType.Out)
    {
        if (!IsValid) return null;
        var tween = Visuals.CreateTween();
        tween.TweenProperty(Visuals, "global_position", globalFeet, time).SetTrans(trans).SetEase(ease);
        return tween;
    }

    /// <summary>Jumps in an arc to <paramref name="globalFeet"/>.</summary>
    public void JumpTo(Vector2 globalFeet, float time, float height)
    {
        if (!IsValid) return;
        var from = Visuals.GlobalPosition;
        var tween = Visuals.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            if (!IsValid) return;
            var pos = from.Lerp(globalFeet, t);
            pos.Y -= height * 4f * t * (1f - t);
            Visuals.GlobalPosition = pos;
        }), 0f, 1f, time);
    }

    public void SnapTo(Vector2 globalFeet)
    {
        if (IsValid) Visuals.GlobalPosition = globalFeet;
    }

    /// <summary>Faces right (true) or left.</summary>
    public void Face(bool right)
    {
        if (!IsValid) return;
        var x = Math.Abs(_homeScale.X) * (right ? 1f : -1f);
        Visuals.Scale = new Vector2(x, Visuals.Scale.Y);
    }

    public void Fade(float alpha, float time)
    {
        if (!IsValid) return;
        var tween = Visuals.CreateTween();
        tween.TweenProperty(Visuals, "modulate:a", alpha, time);
    }

    public void ReturnHome(float time)
    {
        if (!IsValid) return;
        Face(true);
        var tween = Visuals.CreateTween().SetParallel();
        tween.TweenProperty(Visuals, "position", _homeLocal, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(Visuals, "rotation", 0f, time);
        tween.TweenProperty(Visuals, "scale", _homeScale, time);
    }

    private int _homeZ;
    private bool _steppedForward;

    /// <summary>
    /// Steps to <paramref name="globalFeet"/>, drawn in front of everyone (the player character included), facing right.
    /// <see cref="StepBack"/> returns it to its place, behind them again.
    /// </summary>
    public Tween? StepForward(Vector2 globalFeet, float time)
    {
        if (!IsValid) return null;
        if (!_steppedForward) _homeZ = Visuals.ZIndex;
        _steppedForward = true;
        Visuals.ZIndex = 20;
        Face(true);
        return MoveTo(globalFeet, time);
    }

    /// <summary>Back to its place after <see cref="StepForward"/>, drawn behind the player character again once there.</summary>
    public void StepBack(float time)
    {
        if (!IsValid || !_steppedForward) return;
        var tween = Visuals.CreateTween();
        tween.TweenProperty(Visuals, "position", _homeLocal, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(Visuals)) return;
            Visuals.ZIndex = _homeZ;
            _steppedForward = false;
        }));
    }

    /// <summary>End of the finale: a spawned character goes away, a player is put back exactly as they were.</summary>
    public void Release()
    {
        if (!GodotObject.IsInstanceValid(Visuals)) return;
        if (Spawned)
        {
            Visuals.QueueFree();
            return;
        }
        Visuals.Position = _homeLocal;
        if (_steppedForward) Visuals.ZIndex = _homeZ;
        Visuals.Scale = _homeScale;
        Visuals.Rotation = 0f;
        Visuals.Modulate = Colors.White;
        Visuals.Visible = true;
    }
}

/// <summary>
/// Hands out the damage numbers of one finale attack: <paramref name="hits"/> parts of <paramref name="share"/>, a little
/// uneven, adding up exactly to it. Seeded, so every client shows the same numbers (no shared RNG used).
/// </summary>
internal sealed class FinaleHits(long share, int hits, int seed)
{
    private readonly Random _rng = new(seed);
    private long _left = share;
    private int _hitsLeft = Math.Max(1, hits);

    public long Left => _left;

    public int Next()
    {
        if (_hitsLeft <= 1)
        {
            var last = _left;
            _left = 0;
            _hitsLeft = 0;
            return (int)Math.Min(int.MaxValue, last);
        }
        var even = (double)_left / _hitsLeft;
        var part = (long)Math.Max(0, Math.Round(even * (0.6 + _rng.NextDouble() * 0.8)));
        part = Math.Min(part, _left);
        _left -= part;
        _hitsLeft--;
        return (int)Math.Min(int.MaxValue, part);
    }
}

/// <summary>What every finale attack gets: the Architect, the stage and the damage to show.</summary>
internal sealed class FinaleContext(StrifeArchitect architect, Random cosmetic)
{
    public StrifeArchitect Architect { get; } = architect;
    public Creature ArchitectCreature => Architect.Creature;

    /// <summary>For looks only (directions, offsets): seeded, the same on every client.</summary>
    public Random Cosmetic { get; } = cosmetic;

    public NCreature? ArchitectNode => ArchitectCreature.GetCreatureNode();

    public Rect2 ArchitectBounds => ArchitectNode is { } node && GodotObject.IsInstanceValid(node.Visuals)
        ? node.Visuals.Bounds.GetGlobalRect()
        : new Rect2(Viewport.GetCenter(), Vector2.One);

    public Vector2 ArchitectCenter => ArchitectBounds.GetCenter();

    /// <summary>The Architect's feet (global).</summary>
    public Vector2 ArchitectFeet => ArchitectNode is { } node && GodotObject.IsInstanceValid(node.Visuals)
        ? node.Visuals.GlobalPosition
        : ArchitectCenter;

    public Rect2 Viewport => NCombatRoom.Instance is { } room && GodotObject.IsInstanceValid(room)
        ? room.GetViewportRect()
        : new Rect2(0f, 0f, 1920f, 1080f);

    /// <summary>In front of the room's creatures.</summary>
    public Node? FrontLayer => NCombatRoom.Instance?.CombatVfxContainer;

    /// <summary>Behind the room's creatures.</summary>
    public Node? BackLayer => NCombatRoom.Instance?.BackCombatVfxContainer;

    /// <summary>Spot in front of (to the left of) the Architect for an attacker of that width (feet, global).</summary>
    public Vector2 InFrontOfArchitect(FinaleActor actor, float gap = 0.15f)
    {
        var bounds = ArchitectBounds;
        var width = actor.Bounds.Size.X;
        return new Vector2(bounds.Position.X - width * (0.35f + gap), ArchitectFeet.Y);
    }

    /// <summary>Behind (to the right of) the Architect.</summary>
    public Vector2 BehindArchitect(FinaleActor actor)
    {
        var bounds = ArchitectBounds;
        return new Vector2(bounds.End.X + actor.Bounds.Size.X * 0.3f, ArchitectFeet.Y);
    }
}

/// <summary>The finale's shared effects. Visual only; the waits are the game's (the same on every client).</summary>
internal static class FinaleFx
{
    private static string FxScene(string name) => Path.Join(MainFile.ResPath, "scenes", "fx", name + ".tscn");

    /// <summary>A finale wait: game time (slow motion stretches it), not cut short by the fight ending.</summary>
    public static Task W(float seconds) => Cmd.Wait(seconds, ignoreCombatEnd: true);

    /// <summary>
    /// One hit on the Architect, like the base game's Act 3 cutscene: the damage number over him (its usual spot), a spark,
    /// a hit effect, and his hurt animation, restarted on every hit.
    /// </summary>
    public static void Hit(FinaleContext ctx, FinaleHits hits, string? vfx = "vfx/vfx_attack_blunt", Color? splash = null,
        bool big = false, Vector2? at = null)
    {
        if (hits.Left <= 0) return;
        var damage = hits.Next();
        var architect = ctx.ArchitectCreature;
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        if (container == null) return;
        // Above a mist (Silent's), like the rest of the hit's feedback
        if (NDamageNumVfx.Create(architect, damage, requireInteractable: false) is { } number)
        {
            number.ZIndex = MistZ + 20;
            container.AddChildSafely(number);
        }
        if (NHitSparkVfx.Create(architect, requireInteractable: false) is { } spark)
        {
            spark.ZIndex = MistZ + 20;
            container.AddChildSafely(spark);
        }
        if (vfx != null) VfxCmd.PlayOnCreatureCenter(architect, vfx);
        // His "takes damage" sound, like any monster hit
        if (architect.Monster?.TakeDamageSfx is { } sfx) SfxCmd.Play(sfx);
        if (splash is { } color) Splash(at ?? ctx.ArchitectCenter, color, big ? 2f : 1f);
        Hurt(ctx);
        NGame.Instance?.ScreenShake(big ? ShakeStrength.Strong : ShakeStrength.Weak, big ? ShakeDuration.Normal : ShakeDuration.Short);
    }

    /// <summary>His hurt animation from the start (the animator's "Hit" doesn't restart it while it's already playing).</summary>
    public static void Hurt(FinaleContext ctx)
    {
        if (ctx.ArchitectNode is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return;
        try
        {
            if (node.Visuals.SpineBody is { } spine && spine.HasAnimation("hurt"))
            {
                spine.GetAnimationState().SetAnimation("hurt", false);
                spine.GetAnimationState().AddAnimation("idle_loop", 0f, true);
                return;
            }
        }
        catch (Exception) { /* fall back to the trigger */ }
        node.SetAnimationTrigger("Hit");
    }

    /// <summary>
    /// His hurt animation once more, in slow motion (only his: <paramref name="speed"/> of its normal speed), held on its
    /// last frame: the final blow, as the screen fades to white. <see cref="ResetArchitect"/> puts his speed back.
    /// </summary>
    public static void SlowHurt(FinaleContext ctx, float speed)
    {
        if (ctx.ArchitectNode is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return;
        try
        {
            if (node.Visuals.SpineBody is { } spine && spine.HasAnimation("hurt"))
            {
                var state = spine.GetAnimationState();
                state.SetTimeScale(speed);
                state.SetAnimation("hurt", false);
                _slowed = spine;
                return;
            }
        }
        catch (Exception) { /* fall back to the trigger */ }
        node.SetAnimationTrigger("Hit");
    }

    private static MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaSprite? _slowed;

    /// <summary>Shows whatever damage a finale attack didn't hand out (so the total is always exact).</summary>
    public static void Flush(FinaleContext ctx, FinaleHits hits)
    {
        if (hits.Left > 0) Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
    }

    /// <summary>Slows the whole game down for <paramref name="realSeconds"/> (real time), then back to normal.</summary>
    public static async Task SlowMo(float realSeconds, float scale = 0.2f)
    {
        var previous = Engine.TimeScale;
        Engine.TimeScale = scale;
        try { await W(realSeconds * scale); }
        finally { Engine.TimeScale = previous <= 0 ? 1.0 : previous; }
    }

    /// <summary>A burst of colored particles (blood, sparks).</summary>
    public static void Splash(Vector2 at, Color color, float size = 1f, int amount = 28)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        var particles = new CpuParticles2D
        {
            Emitting = false,
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = amount,
            Lifetime = 0.55,
            Direction = Vector2.Up,
            Spread = 180f,
            Gravity = new Vector2(0f, 900f),
            InitialVelocityMin = 220f * size,
            InitialVelocityMax = 520f * size,
            ScaleAmountMin = 4f * size,
            ScaleAmountMax = 9f * size,
            Color = color,
        };
        container.AddChild(particles);
        particles.GlobalPosition = at;
        particles.Emitting = true;
        var timer = particles.GetTree().CreateTimer(1.2);
        timer.Timeout += () => { if (GodotObject.IsInstanceValid(particles)) particles.QueueFree(); };
    }

    private static Texture2D? _glow;

    /// <summary>White radial gradient, opaque at the center and transparent at the edge.</summary>
    public static Texture2D Glow => _glow ??= new GradientTexture2D
    {
        Width = 128,
        Height = 128,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.4f, 1f],
            Colors = [new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.5f), new Color(1f, 1f, 1f, 0f)],
        },
    };

    /// <summary>A glowing ball (energy blast, orb, magic) in front of everything, at <paramref name="at"/>.</summary>
    public static Sprite2D? Orb(Vector2 at, Color color, float size)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var sprite = new Sprite2D
        {
            Texture = Glow,
            Modulate = color,
            Scale = Vector2.One * (size / 128f),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        container.AddChild(sprite);
        sprite.GlobalPosition = at;
        return sprite;
    }

    /// <summary>A ball flying from <paramref name="from"/> to <paramref name="to"/>, then gone.</summary>
    public static void Shoot(Vector2 from, Vector2 to, Color color, float size, float time)
    {
        if (Orb(from, color, size) is not { } orb) return;
        var tween = orb.CreateTween();
        tween.TweenProperty(orb, "global_position", to, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(orb.QueueFree));
    }

    /// <summary>A full-screen color, behind or in front of the creatures, faded in. Free it with <see cref="FadeOutAndFree"/>.</summary>
    public static ColorRect? Screen(Color color, bool behindCreatures, float fadeIn)
    {
        var layer = behindCreatures ? NCombatRoom.Instance?.BackCombatVfxContainer : NCombatRoom.Instance?.CombatVfxContainer;
        if (layer == null) return null;
        var rect = new ColorRect
        {
            Color = color,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(-5000f, -5000f),
            Size = new Vector2(10000f, 10000f),
            Modulate = new Color(1f, 1f, 1f, fadeIn > 0 ? 0f : 1f),
        };
        layer.AddChild(rect);
        if (fadeIn > 0) rect.CreateTween().TweenProperty(rect, "modulate:a", 1f, fadeIn);
        return rect;
    }

    public static void FadeOutAndFree(CanvasItem? item, float time)
    {
        if (item == null || !GodotObject.IsInstanceValid(item)) return;
        var tween = item.CreateTween();
        tween.TweenProperty(item, "modulate:a", 0f, time);
        tween.TweenCallback(Callable.From(item.QueueFree));
    }

    private const string LookKey = "strife_finale";
    private static readonly List<CanvasItem> Hidden = [];
    private static readonly List<(NCreature? Node, CanvasItem? Body)> Silhouetted = [];

    /// <summary>
    /// Only <paramref name="keep"/> (and the Architect) stay on screen, as black silhouettes; every other creature and
    /// finale actor is hidden. <see cref="EndIsolate"/> puts everything back.
    /// </summary>
    /// <param name="look">The kept ones' look (default: white with a black outline).</param>
    /// <param name="hideOthers">Hide everyone else (else they're left as they are, e.g. under a mist).</param>
    /// <param name="raiseTo">Draws the kept ones (and the Architect) at that z index, e.g. above a mist.</param>
    public static void Isolate(FinaleContext ctx, IEnumerable<FinaleActor> keep, IEnumerable<FinaleActor> actors,
        Material? look = null, bool hideOthers = true, int? raiseTo = null)
    {
        EndIsolate();
        if (NCombatRoom.Instance is not { } room) return;
        look ??= CreatureLook.Silhouette;
        var kept = keep.ToList();
        var keptNodes = kept.Where(a => !a.Spawned).Select(a => a.Player?.Creature.GetCreatureNode()).ToHashSet();
        foreach (var node in room.CreatureNodes.Where(GodotObject.IsInstanceValid))
        {
            if (node == ctx.ArchitectNode || keptNodes.Contains(node))
            {
                CreatureLook.SetMaterial(node, LookKey, CreatureLook.ImpactFramePriority, look);
                Silhouetted.Add((node, null));
                Raise(node, raiseTo);
            }
            else if (hideOthers && node.Visible)
            {
                node.Visible = false;
                Hidden.Add(node);
            }
        }
        foreach (var actor in actors.Where(a => a.Spawned && a.IsValid))
        {
            if (kept.Contains(actor))
            {
                if (actor.Body is { } body)
                {
                    // A Spine body takes it as its "normal material" (like CreatureLook does for the room's creatures)
                    if (actor.Visuals.SpineBody != null)
                    {
                        body.Call("set_normal_material", look);
                        SpineLooked.Add(body);
                    }
                    else
                    {
                        body.Material = look;
                        Silhouetted.Add((null, body));
                    }
                }
                Raise(actor.Visuals, raiseTo);
            }
            else if (hideOthers && actor.Visuals.Visible)
            {
                actor.Visuals.Visible = false;
                Hidden.Add(actor.Visuals);
            }
        }
    }

    private static readonly List<(CanvasItem Item, int Z)> Raised = [];
    private static readonly List<CanvasItem> SpineLooked = [];

    private static void Raise(CanvasItem item, int? z)
    {
        if (z is not { } to) return;
        Raised.Add((item, item.ZIndex));
        item.ZIndex = to;
    }

    private static ShaderMaterial? _blackSilhouette;

    /// <summary>Pitch-black bodies (the silhouette shader, filled black).</summary>
    public static Material BlackSilhouette
    {
        get
        {
            if (_blackSilhouette != null) return _blackSilhouette;
            var shader = (CreatureLook.Silhouette as ShaderMaterial)?.Shader;
            _blackSilhouette = new ShaderMaterial { Shader = shader };
            _blackSilhouette.SetShaderParameter("fill_color", Colors.Black);
            _blackSilhouette.SetShaderParameter("line_color", Colors.Black);
            return _blackSilhouette;
        }
    }

    /// <summary>The z index of <see cref="Mist"/>; things meant to show through it go above.</summary>
    public const int MistZ = 40;

    /// <summary>
    /// A thick green mist over everyone (in front of the creatures, drifting): what's under it is barely seen. Raise what
    /// should stand out above <see cref="MistZ"/>.
    /// </summary>
    public static Node2D? Mist(FinaleContext ctx, Color color, float fadeIn)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var view = ctx.Viewport;
        var mist = new Node2D { ZIndex = MistZ, Modulate = new Color(1f, 1f, 1f, 0f) };
        container.AddChild(mist);
        mist.GlobalPosition = Vector2.Zero;
        mist.AddChild(new ColorRect
        {
            Color = color,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(-5000f, -5000f),
            Size = new Vector2(10000f, 10000f),
        });
        // Thicker drifting patches
        var rng = ctx.Cosmetic;
        for (var i = 0; i < 9; i++)
        {
            var size = view.Size.Y * (0.6f + (float)rng.NextDouble() * 0.5f);
            var cloud = new Sprite2D
            {
                Texture = Glow,
                Modulate = new Color(color.Lightened(0.25f), 0.55f),
                Scale = new Vector2(size * 1.6f, size) / 128f,
            };
            mist.AddChild(cloud);
            var from = view.Position + new Vector2((float)rng.NextDouble() * view.Size.X, (float)rng.NextDouble() * view.Size.Y);
            cloud.GlobalPosition = from;
            var drift = cloud.CreateTween().SetLoops();
            drift.TweenProperty(cloud, "global_position", from + new Vector2(-260f, 30f), 2.5f).SetTrans(Tween.TransitionType.Sine);
            drift.TweenProperty(cloud, "global_position", from, 2.5f).SetTrans(Tween.TransitionType.Sine);
        }
        mist.CreateTween().TweenProperty(mist, "modulate:a", 1f, fadeIn);
        return mist;
    }

    public static void EndIsolate()
    {
        foreach (var (item, z) in Raised) if (GodotObject.IsInstanceValid(item)) item.ZIndex = z;
        Raised.Clear();
        foreach (var body in SpineLooked.Where(GodotObject.IsInstanceValid)) body.Call("set_normal_material", new Variant());
        SpineLooked.Clear();
        foreach (var item in Hidden.Where(GodotObject.IsInstanceValid)) item.Visible = true;
        Hidden.Clear();
        foreach (var (node, body) in Silhouetted)
        {
            if (node != null && GodotObject.IsInstanceValid(node)) CreatureLook.SetMaterial(node, LookKey, CreatureLook.ImpactFramePriority, null);
            if (body != null && GodotObject.IsInstanceValid(body)) body.Material = null;
        }
        Silhouetted.Clear();
    }

    /// <summary>A quick colored flash (a hit's color).</summary>
    public static void Flash(Vector2 at, Color color, float size, float time = 0.25f)
    {
        if (Orb(at, color, size) is not { } flash) return;
        flash.ZIndex = MistZ + 20;
        var tween = flash.CreateTween().SetParallel();
        tween.TweenProperty(flash, "scale", flash.Scale * 1.6f, time);
        tween.TweenProperty(flash, "modulate:a", 0f, time);
        tween.Chain().TweenCallback(Callable.From(flash.QueueFree));
    }

    /// <summary>One of the Defect's real orbs (its idle animation), in front of the creatures. Null if it can't be made.</summary>
    public static Node2D? RealOrb(OrbModel orb, Vector2 at, float scale = 1f)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        try
        {
            var sprite = orb.CreateSprite();
            container.AddChild(sprite);
            sprite.GlobalPosition = at;
            sprite.Scale = Vector2.One * scale;
            if (sprite.GetNodeOrNull("SpineSkeleton") is { } skeleton)
            {
                sprite.RunWhenSpineReady(new MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaSprite(skeleton), state => state.SetAnimation("idle_loop"));
            }
            return sprite;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no sprite for {orb.Id.Entry}: {e.Message}");
            return null;
        }
    }

    /// <summary>That orb's own evoke effect, aimed at <paramref name="target"/> (lightning strike, frost burst, dark blast...).</summary>
    public static void Evoke(Node2D? orb, Vector2 target)
    {
        if (orb is not MegaCrit.Sts2.Core.Nodes.Orbs.NOrbVfx vfx || !GodotObject.IsInstanceValid(vfx)) return;
        try { vfx.OnEvoke([target]); }
        catch (Exception e) { MainFile.Logger.Warn($"[Strife] Finale: orb evoke failed: {e.Message}"); }
    }

    /// <summary>Afterimages trailing that actor (Hyper Guard's), or off.</summary>
    public static Node2D? Afterimages(FinaleActor actor, Color color)
    {
        if (!actor.IsValid) return null;
        var afterimage = GD.Load<PackedScene>(FxScene("afterimage")).Instantiate<Node2D>();
        actor.Visuals.AddChild(afterimage);
        actor.Visuals.MoveChild(afterimage, 0);
        afterimage.Call("set_style", color);
        afterimage.Call("set_facing", 1f);
        afterimage.Call("set_body", actor.Visuals.GetCurrentBody());
        afterimage.Call("set_active", true);
        return afterimage;
    }

    public static void StopAfterimages(Node2D? afterimage)
    {
        if (afterimage == null || !GodotObject.IsInstanceValid(afterimage)) return;
        afterimage.Call("set_active", false);
        var timer = afterimage.GetTree().CreateTimer(0.6);
        timer.Timeout += () => { if (GodotObject.IsInstanceValid(afterimage)) afterimage.QueueFree(); };
    }

    /// <summary>Come What May's speed lines over the whole screen, behind that actor.</summary>
    public static void Speedlines(FinaleActor actor)
    {
        if (!actor.IsValid) return;
        var speedlines = GD.Load<PackedScene>(FxScene("come_what_may_speedlines")).Instantiate<Node2D>();
        actor.Visuals.AddChild(speedlines);
        actor.Visuals.MoveChild(speedlines, 0);
        speedlines.Call("play");
    }

    /// <summary>Instant transmission: a thin bright beam where the actor vanishes or appears.</summary>
    public static void Beam(Vector2 center, float height, Color color)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        var beam = new ColorRect
        {
            Color = new Color(color, 0.9f),
            Size = new Vector2(14f, height),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        container.AddChild(beam);
        beam.GlobalPosition = new Vector2(center.X - 7f, center.Y - height * 0.5f);
        var tween = beam.CreateTween().SetParallel();
        tween.TweenProperty(beam, "size:x", 0f, 0.2);
        tween.TweenProperty(beam, "position:x", beam.Position.X + 7f, 0.2);
        tween.TweenProperty(beam, "modulate:a", 0f, 0.2);
        tween.Chain().TweenCallback(Callable.From(beam.QueueFree));
    }

    /// <summary>Instant transmission: speed lines converging on a point for a split second.</summary>
    public static void SpeedBurst(Vector2 center, Color color)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        for (var i = 0; i < 10; i++)
        {
            var angle = Mathf.Tau * i / 10f;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var line = new Line2D { Width = 4f, DefaultColor = new Color(color, 0.85f) };
            line.AddPoint(dir * 160f);
            line.AddPoint(dir * 60f);
            container.AddChild(line);
            line.GlobalPosition = center;
            var tween = line.CreateTween().SetParallel();
            tween.TweenProperty(line, "scale", Vector2.One * 0.2f, 0.18);
            tween.TweenProperty(line, "modulate:a", 0f, 0.18);
            tween.Chain().TweenCallback(Callable.From(line.QueueFree));
        }
    }

    /// <summary>The Architect's visuals (moved around by some attacks, put back by <see cref="ResetArchitect"/>).</summary>
    public static NCreatureVisuals? ArchitectVisuals(FinaleContext ctx) =>
        ctx.ArchitectNode is { } node && GodotObject.IsInstanceValid(node.Visuals) ? node.Visuals : null;

    private static Vector2? _architectHome;
    private static Vector2? _architectScale;

    public static void RememberArchitect(FinaleContext ctx)
    {
        if (ArchitectVisuals(ctx) is not { } visuals) return;
        _architectHome = visuals.Position;
        _architectScale = visuals.Scale;
    }

    public static void ResetArchitect(FinaleContext ctx, float time)
    {
        if (_slowed != null)
        {
            try { _slowed.GetAnimationState().SetTimeScale(1f); }
            catch (Exception) { /* freed */ }
            _slowed = null;
        }
        if (ArchitectVisuals(ctx) is not { } visuals || _architectHome is not { } home || _architectScale is not { } scale) return;
        var tween = visuals.CreateTween().SetParallel();
        tween.TweenProperty(visuals, "position", home, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(visuals, "scale", scale, time);
        tween.TweenProperty(visuals, "rotation", 0f, time);
        tween.TweenProperty(visuals, "modulate", Colors.White, time);
    }
}

/// <summary>
/// The combat UI hidden for the whole finale: every creature's health bar (with its buffs, and the Architect's Ring bars),
/// the players' Ring gauges, and the Gunvolt mod's HUD (its nodes are found by name: no dependency on it). The game and
/// both mods show these again on their own (timers, refreshes), so they're kept hidden right before every frame is drawn
/// (after all of those have run, so nothing flashes) until
/// <see cref="Restore"/> puts back the ones that were showing. Visual only.
/// </summary>
internal static class FinaleUi
{
    /// <summary>The Gunvolt mod's HUD roots: the duo's HUD, another character's EP/Kudos, the marks on enemies.</summary>
    private static readonly HashSet<string> GunvoltUiNames = ["GvcDuoUi", "GvcOtherHud", "GvcEnemyMarks"];
    private const string RingGaugeName = "StrifeRingGauge";

    private static readonly Dictionary<CanvasItem, bool> Hidden = [];
    private static bool _hooked;

    /// <summary>Whether the finale is hiding the UI (the Ring gauge then stays off on its own).</summary>
    public static bool Active { get; private set; }

    public static void Hide()
    {
        Restore();
        if (NCombatRoom.Instance is not { } room) return;
        Active = true;
        foreach (var node in room.CreatureNodes.Where(GodotObject.IsInstanceValid))
        {
            if (node.GetNodeOrNull<CanvasItem>("%HealthBar") is { } healthBar) Track(healthBar);
            Collect(node);
        }
        RenderingServer.FramePreDraw += KeepHidden;
        _hooked = true;
        KeepHidden();
    }

    private static void Collect(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is CanvasItem item && (child.Name == RingGaugeName || GunvoltUiNames.Contains(child.Name)))
            {
                Track(item);
                continue;
            }
            Collect(child);
        }
    }

    private static void Track(CanvasItem item) => Hidden.TryAdd(item, item.Visible);

    private static void KeepHidden()
    {
        foreach (var item in Hidden.Keys)
        {
            if (GodotObject.IsInstanceValid(item) && item.Visible) item.Visible = false;
        }
    }

    public static void Restore()
    {
        if (_hooked) RenderingServer.FramePreDraw -= KeepHidden;
        _hooked = false;
        Active = false;
        foreach (var (item, wasVisible) in Hidden)
        {
            if (GodotObject.IsInstanceValid(item)) item.Visible = wasVisible;
        }
        Hidden.Clear();
    }
}
