using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Code animations for the Procuror's fight: Trixie and the Whimsical Hats are static sprites (rendered from Jordo76's
/// Trixie puppet rig), animated with tweens on their "%Visuals" sprite. Purely visual: never touches game state.
/// Hat anims from the art list: Idle Fly (bob), Idle Ground, Attack (lunge), Stunned (fall), Daze (spin), Lift Off.
/// Trixie: Idle (sways forward and back from her hooves), Win (hops), Leave (fade out to the right), and three posed sprites (same canvas as her idle
/// one, rendered from the rig with posed legs and expressions): Attack (paw forward, smug), Cast (paw up, eyes closed,
/// mouth open), Defeat (turns right Paper Mario style, then runs off with a two-frame run cycle).
/// Hit and Death use the game's defaults.
/// </summary>
public static class ProcurorVisuals
{
    private const float GroundDrop = 45f; //todo : choose value
    private const float BobHeight = 8f;

    private sealed class State
    {
        public Vector2 basePosition;
        public Tween? loop;
        public Texture2D? idleTexture;
        public int poseToken;
        public bool defeated;
        public bool footPivot;
    }

    private static string TexturePath(string name) => Path.Join(MainFile.ResPath, "images", "monsters", name);
    private static readonly string AttackPose = TexturePath("trixie_attack.png");
    private static readonly string CastPose = TexturePath("trixie_cast.png");
    private static readonly string[] RunPoses = [TexturePath("trixie_run_1.png"), TexturePath("trixie_run_2.png")];

    private static Texture2D? LoadTexture(string path) =>
        ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;

    private static readonly ConditionalWeakTable<Node2D, State> States = new();

    private static Node2D? Body(Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        var body = node?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
        if (body == null || !GodotObject.IsInstanceValid(body)) return null;
        StateOf(body); // remembers its resting position on first use
        return body;
    }

    private static State StateOf(Node2D body) => States.GetValue(body, b => new State { basePosition = b.Position });

    private static void StopLoop(Node2D body)
    {
        var state = StateOf(body);
        state.loop?.Kill();
        state.loop = null;
    }

    /// <summary>Hat: Idle Fly, a slow bob around its resting point.</summary>
    public static void HatFly(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        StopLoop(body);
        var state = StateOf(body);
        var y = state.basePosition.Y;
        body.Rotation = 0f;
        var tween = body.CreateTween().SetLoops();
        tween.TweenProperty(body, "position:y", y - BobHeight, 0.9f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(body, "position:y", y + BobHeight, 0.9f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        state.loop = tween;
    }

    /// <summary>Hat: Stunned, falls to the ground and tips over (Idle Ground until it lifts off).</summary>
    public static void HatGround(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        StopLoop(body);
        var state = StateOf(body);
        var tween = body.CreateTween().SetParallel();
        tween.TweenProperty(body, "position:y", state.basePosition.Y + GroundDrop, 0.35f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(body, "rotation", 0.35f, 0.35f);
    }

    /// <summary>Hat: Lift Off, back up in the air, then Idle Fly.</summary>
    public static void HatLiftOff(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        StopLoop(body);
        var state = StateOf(body);
        var tween = body.CreateTween().SetParallel();
        tween.TweenProperty(body, "position:y", state.basePosition.Y, 0.5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(body, "rotation", 0f, 0.5f);
        tween.Chain().TweenCallback(Callable.From(() => HatFly(creature)));
    }

    /// <summary>Hat: Daze, a full spin.</summary>
    public static void HatSpin(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var start = body.Rotation;
        body.CreateTween().TweenProperty(body, "rotation", start + Mathf.Tau, 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>Hat: Attack, a swoop towards the players.</summary>
    public static void HatLunge(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var x = StateOf(body).basePosition.X;
        var tween = body.CreateTween();
        tween.TweenProperty(body, "position:x", x - 60f, 0.15f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(body, "position:x", x, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>A replacement hat (Stack), popping in where the last one fell. Then Idle Fly.</summary>
    public static void PopIn(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var scale = body.Scale;
        body.Scale = Vector2.Zero;
        var tween = body.CreateTween();
        tween.TweenProperty(body, "scale", scale, 0.35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => HatFly(creature)));
    }

    /// <summary>Trixie's sway: how far she tips each way (radians) and how long a full forward-and-back takes.</summary>
    private const float SwayAngle = 0.025f; //todo : choose value
    private const float SwayPeriod = 2.6f;

    /// <summary>
    /// Trixie: Idle, a slow sway forward and back, pivoting on her hooves. Her sprite is centered on its texture, so
    /// the texture is moved up by half its height and the node down by as much: the node's origin (the rotation pivot)
    /// ends up at the bottom of the sprite, and she looks exactly where she was.
    /// </summary>
    public static void TrixieIdle(Creature creature)
    {
        if (Body(creature) is not Sprite2D sprite || sprite.Texture == null) return;
        var state = StateOf(sprite);
        if (state.defeated) return;

        if (!state.footPivot)
        {
            state.footPivot = true;
            var half = sprite.Texture.GetSize().Y / 2f;
            sprite.Offset += new Vector2(0f, -half);
            sprite.Position += new Vector2(0f, half * sprite.Scale.Y);
            state.basePosition += new Vector2(0f, half * sprite.Scale.Y);
        }

        StopLoop(sprite);
        // She faces left: a negative rotation tips her top to the left, forward
        var tween = sprite.CreateTween().SetLoops();
        tween.TweenProperty(sprite, "rotation", -SwayAngle, SwayPeriod / 2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(sprite, "rotation", SwayAngle * 0.6f, SwayPeriod / 2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        state.loop = tween;
    }

    /// <summary>
    /// Shows a posed sprite of Trixie for a moment, then her idle one (unless another pose took over meanwhile).
    /// </summary>
    private static void HoldPose(Creature creature, string path, float seconds, Action<Sprite2D>? extra = null)
    {
        if (Body(creature) is not Sprite2D sprite || LoadTexture(path) is not { } texture) return;
        var state = StateOf(sprite);
        if (state.defeated) return;
        state.idleTexture ??= sprite.Texture;
        var token = ++state.poseToken;
        sprite.Texture = texture;
        extra?.Invoke(sprite);
        sprite.CreateTween().TweenCallback(Callable.From(() =>
        {
            if (state.poseToken == token && !state.defeated) sprite.Texture = state.idleTexture;
        })).SetDelay(seconds);
    }

    /// <summary>Trixie: Attack, puts a paw forward with a smug grin (her hats attack).</summary>
    public static void TrixieAttack(Creature creature) => HoldPose(creature, AttackPose, 0.9f, sprite =>
    {
        var x = StateOf(sprite).basePosition.X;
        var tween = sprite.CreateTween();
        tween.TweenProperty(sprite, "position:x", x - 14f, 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(sprite, "position:x", x, 0.4f).SetDelay(0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
    });

    /// <summary>Trixie: Cast, paw up, eyes closed, mouth open, with a magic glow (her hats' debuffs, her own).</summary>
    public static void TrixieCast(Creature creature) => HoldPose(creature, CastPose, 1.0f, sprite =>
    {
        var tween = sprite.CreateTween();
        tween.TweenProperty(sprite, "modulate", new Color(1.45f, 1.15f, 1.8f), 0.2f);
        tween.TweenProperty(sprite, "modulate", Colors.White, 0.6f).SetDelay(0.2f);
    });

    /// <summary>
    /// Trixie: Defeat. Turns to face right Paper Mario style (squash to a sliver, flip, unsquash), then runs off stage
    /// right on a two-frame run cycle.
    /// She's killed the moment her last hat falls (the game kills leftover secondary enemies) and her node is removed,
    /// so this plays on a stand-in copy of her sprite, added next to her creature node: hers is hidden.
    /// </summary>
    public static void TrixieDefeat(Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (Body(creature) is not Sprite2D sprite || node?.GetParent() is not { } stage) return;
        var state = StateOf(sprite);
        if (state.defeated) return;
        state.defeated = true;
        state.poseToken++;
        StopLoop(sprite);

        var runner = new Sprite2D
        {
            Texture = state.idleTexture ?? sprite.Texture,
            Offset = sprite.Offset,
            Centered = sprite.Centered,
            FlipH = sprite.FlipH,
            TextureFilter = sprite.TextureFilter,
            ZIndex = node.ZIndex,
        };
        stage.AddChild(runner);
        stage.MoveChild(runner, node.GetIndex() + 1);
        runner.GlobalTransform = sprite.GlobalTransform;
        runner.Rotation = 0f;
        sprite.Visible = false;

        var run = RunPoses.Select(LoadTexture).OfType<Texture2D>().ToArray();
        var scaleX = runner.Scale.X;
        var tween = runner.CreateTween();
        tween.TweenProperty(runner, "scale:x", 0f, 0.14f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => runner.FlipH = !runner.FlipH));
        tween.TweenProperty(runner, "scale:x", scaleX, 0.14f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(0.25f);

        const int steps = 14;
        const float step = 0.09f;
        for (var i = 0; i < steps; i++)
        {
            var frame = i;
            if (run.Length > 0) tween.TweenCallback(Callable.From(() => runner.Texture = run[frame % run.Length]));
            tween.TweenInterval(step);
        }
        tween.TweenCallback(Callable.From(runner.QueueFree));

        // Runs while the cycle plays, fading out at the end
        var runTween = runner.CreateTween();
        runTween.TweenInterval(0.53f);
        runTween.TweenProperty(runner, "position:x", runner.Position.X + 900f, steps * step).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        runTween.Parallel().TweenProperty(runner, "modulate:a", 0f, 0.35f).SetDelay(steps * step - 0.35f);
    }

    /// <summary>Trixie: Win, two smug hops.</summary>
    public static void TrixieWin(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var y = StateOf(body).basePosition.Y;
        var tween = body.CreateTween();
        for (var i = 0; i < 2; i++)
        {
            tween.TweenProperty(body, "position:y", y - 25f, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(body, "position:y", y, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
    }

    /// <summary>Trixie: Leave, exits stage right.</summary>
    public static void Leave(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        StopLoop(body);
        body.Rotation = 0f;
        var tween = body.CreateTween().SetParallel();
        tween.TweenProperty(body, "position:x", body.Position.X + 140f, 0.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(body, "modulate:a", 0f, 0.6f);
    }

    /// <summary>A big centered message ("Cornered…", "X completely ruined The Procuror's performance.").</summary>
    public static void Message(string text)
    {
        if (NFullscreenTextVfx.Create(text) is { } vfx)
        {
            NCombatRoom.Instance?.AddChildSafely(vfx);
        }
    }
}
