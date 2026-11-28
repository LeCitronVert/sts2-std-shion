using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Chaos Emeralds the Act 4 Architect still holds, circling above his head (a flat ellipse, the ones at the back
/// smaller and darker). An emerald leaves the circle when he gives it to a boss, and is gone for good once the players win
/// it back. Rebuilt on <see cref="StrifeArchitect.EmeraldsChanged"/>. Visual only.
/// </summary>
public static class EmeraldOrbit
{
    private const string NodeName = "StrifeEmeraldOrbit";
    private const float RadiusX = 150f;
    private const float RadiusY = 34f;
    private const float HeightAboveHead = 70f;
    private const float EmeraldSize = 46f;
    private const float TurnsPerSecond = 0.12f;

    private static bool _subscribed;

    /// <summary>Called once at mod load.</summary>
    public static void Init()
    {
        if (_subscribed) return;
        _subscribed = true;
        StrifeArchitect.EmeraldsChanged += architect => Callable.From(() => Rebuild(architect)).CallDeferred();
    }

    private static void Rebuild(StrifeArchitect architect)
    {
        if (TestMode.IsOn) return;
        var node = architect.Creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals)) return;

        visuals.GetNodeOrNull(NodeName)?.QueueFree();
        var colors = architect.OrbitingEmeralds.ToList();
        if (colors.Count == 0 || architect.Creature.IsDead) return;

        var bounds = new Rect2(visuals.Bounds.Position, visuals.Bounds.Size);
        var orbit = new Node2D { Name = NodeName, Position = new Vector2(bounds.GetCenter().X, bounds.Position.Y - HeightAboveHead) };
        visuals.AddChild(orbit);

        var sprites = new List<Sprite2D>();
        foreach (var color in colors)
        {
            var path = $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(color)}.png".RelicImagePath();
            if (!ResourceLoader.Exists(path)) continue;
            var texture = GD.Load<Texture2D>(path);
            var sprite = new Sprite2D { Texture = texture };
            var size = Math.Max(texture.GetWidth(), texture.GetHeight());
            sprite.Scale = Vector2.One * (EmeraldSize / Math.Max(1, size));
            orbit.AddChild(sprite);
            sprites.Add(sprite);
        }
        if (sprites.Count == 0) return;

        var baseScales = sprites.Select(s => s.Scale).ToList();
        var tree = orbit.GetTree();
        var time = 0d;
        void Spin()
        {
            if (!GodotObject.IsInstanceValid(orbit))
            {
                tree.ProcessFrame -= Spin;
                return;
            }
            time += orbit.GetProcessDeltaTime();
            for (var i = 0; i < sprites.Count; i++)
            {
                var angle = (float)(time * TurnsPerSecond * Math.Tau) + i * (float)Math.Tau / sprites.Count;
                var depth = (MathF.Sin(angle) + 1f) * 0.5f; // 0 = back, 1 = front
                var sprite = sprites[i];
                sprite.Position = new Vector2(MathF.Cos(angle) * RadiusX, MathF.Sin(angle) * RadiusY + MathF.Sin((float)time * 2.2f + i) * 4f);
                sprite.Scale = baseScales[i] * (0.75f + 0.25f * depth);
                var shade = 0.6f + 0.4f * depth;
                sprite.Modulate = new Color(shade, shade, shade);
                sprite.ZIndex = depth > 0.5f ? 1 : -1;
            }
        }
        tree.ProcessFrame += Spin;
        orbit.TreeExiting += () => tree.ProcessFrame -= Spin;
        Spin();
    }
}
