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
/// Trixie: Summon (pop), Win (hops), Leave (fade out to the right). Hit and Death use the game's defaults.
/// </summary>
public static class ProcurorVisuals
{
    private const float GroundDrop = 90f; //todo : choose value
    private const float BobHeight = 14f;

    private sealed class State
    {
        public Vector2 basePosition;
        public Tween? loop;
    }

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
        tween.TweenProperty(body, "position:x", x - 110f, 0.15f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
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

    /// <summary>Trixie: Summon, a showy pop with a flash.</summary>
    public static void TrixieSummon(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var scale = body.Scale;
        var tween = body.CreateTween();
        tween.TweenProperty(body, "scale", scale * 1.08f, 0.2f).SetTrans(Tween.TransitionType.Sine);
        tween.Parallel().TweenProperty(body, "modulate", new Color(1.6f, 1.4f, 1.9f), 0.2f);
        tween.TweenProperty(body, "scale", scale, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(body, "modulate", Colors.White, 0.3f);
    }

    /// <summary>Trixie: Win, two smug hops.</summary>
    public static void TrixieWin(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        var y = StateOf(body).basePosition.Y;
        var tween = body.CreateTween();
        for (var i = 0; i < 2; i++)
        {
            tween.TweenProperty(body, "position:y", y - 40f, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(body, "position:y", y, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
    }

    /// <summary>Trixie: Leave, exits stage right.</summary>
    public static void Leave(Creature creature)
    {
        if (Body(creature) is not { } body) return;
        StopLoop(body);
        var tween = body.CreateTween().SetParallel();
        tween.TweenProperty(body, "position:x", body.Position.X + 220f, 0.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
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
