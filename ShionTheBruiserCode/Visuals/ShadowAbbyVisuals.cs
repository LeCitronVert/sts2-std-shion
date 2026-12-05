using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Shadow Abby (Monsters/ShadowAbby.cs): Super Form's aura and glow in purple while she's a Shadow Pokémon; when
/// she's rescued the aura fades, she walks up to the players and hops a few times. Purely visual.
/// The aura is re-applied on a short poll: the game refuses to spawn the flames while the creature isn't ready yet.
/// </summary>
public static class ShadowAbbyVisuals
{
    private const float PollInterval = 0.2f;
    private const float ApproachDistance = 220f; //todo : choose value
    private const float HopHeight = 40f;
    private const int Hops = 3;

    private static readonly Color Flame = new(0.62f, 0.2f, 1f);
    private static readonly Color FlameCore = new(0.85f, 0.6f, 1f);
    private static readonly Color Halo = new(0.55f, 0.15f, 0.9f);
    private static readonly Color Light = new(0.7f, 0.4f, 1f);

    private sealed class State
    {
        public SuperFormAura? aura;
        public SuperFormGlow? glow;
        public bool rescued;
    }

    private static readonly ConditionalWeakTable<Creature, State> States = new();

    /// <summary>Start of the fight: the purple aura.</summary>
    public static void Shadow(Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (node?.Visuals == null || States.TryGetValue(creature, out _)) return;

        var bounds = new Rect2(node.Visuals.Bounds.Position, node.Visuals.Bounds.Size);
        var state = new State { aura = new SuperFormAura(node, bounds, Flame, FlameCore) };
        States.AddOrUpdate(creature, state);

        void Poll()
        {
            try
            {
                if (!GodotObject.IsInstanceValid(node)) return;
                var on = !state.rescued && creature.IsAlive;
                state.aura?.SetActive(on);
                if (on && state.glow == null)
                {
                    state.glow = SuperFormGlow.Create(node.Visuals, bounds, node.GetCanvasLayerNode()?.Layer ?? 0, Halo, Light);
                    state.glow.SetActive(true);
                }
            }
            catch (Exception ex)
            {
                MainFile.Logger.Error($"Shadow Abby visuals: {ex}");
            }
        }

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        node.AddChild(timer);
        node.TreeExiting += () => state.aura?.SetActive(false, instant: true);
        Poll();
    }

    /// <summary>Rescued: the aura fades, she comes up to the players and hops.</summary>
    public static void Rescued(Creature creature)
    {
        if (States.TryGetValue(creature, out var state))
        {
            state.rescued = true;
            state.aura?.SetActive(false);
            state.glow?.SetActive(false);
        }

        var body = NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
        if (body == null || !GodotObject.IsInstanceValid(body)) return;

        var start = body.Position;
        var tween = body.CreateTween();
        tween.TweenProperty(body, "position:x", start.X - ApproachDistance, 0.6f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        for (var i = 0; i < Hops; i++)
        {
            tween.TweenProperty(body, "position:y", start.Y - HopHeight, 0.14f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(body, "position:y", start.Y, 0.14f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
    }
}
