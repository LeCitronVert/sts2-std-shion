using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Architect's shockwave when a Ring bar is emptied (<see cref="StrifeArchitect"/>): a white flash, then two rings
/// expanding from him over the whole room, and a strong screen shake. Visual only.
/// </summary>
public static class StrifeShockwaveVfx
{
    private const float FlashTime = 0.35f;
    private const float WaveTime = 0.7f;

    private static readonly Color WaveColor = new(1f, 0.92f, 0.6f);

    public static void Play(Creature architect)
    {
        if (TestMode.IsOn) return;
        NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
        var room = NCombatRoom.Instance;
        if (room?.CombatVfxContainer is not { } container || !GodotObject.IsInstanceValid(container)) return;
        var visuals = architect.GetCreatureNode()?.Visuals;
        var center = visuals != null && GodotObject.IsInstanceValid(visuals)
            ? visuals.Bounds.GetGlobalRect().GetCenter()
            : container.GetViewportRect().GetCenter();

        // Flash over the screen
        var flash = new ColorRect
        {
            Color = new Color(1f, 1f, 1f, 0.75f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(-5000f, -5000f),
            Size = new Vector2(10000f, 10000f),
        };
        container.AddChild(flash);
        var flashTween = flash.CreateTween();
        flashTween.TweenProperty(flash, "color:a", 0f, FlashTime).SetEase(Tween.EaseType.Out);
        flashTween.TweenCallback(Callable.From(flash.QueueFree));

        var reach = container.GetViewportRect().Size.Length() * 1.2f;
        SpawnWave(container, center, reach, 0f, 18f);
        SpawnWave(container, center, reach * 0.8f, 0.12f, 9f);
    }

    private static void SpawnWave(Node container, Vector2 center, float reach, float delay, float width)
    {
        const int points = 72;
        var ring = new Line2D
        {
            Width = width,
            DefaultColor = new Color(WaveColor, 0.9f),
            Closed = true,
            Antialiased = true,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        for (var i = 0; i < points; i++)
        {
            var angle = Mathf.Tau * i / points;
            ring.AddPoint(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
        }
        container.AddChild(ring);
        ring.GlobalPosition = center;
        ring.Scale = Vector2.One * 20f;
        // The width is scaled with the ring: keep it the same on screen
        var tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * reach, WaveTime).SetDelay(delay)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenMethod(Callable.From<float>(s => ring.Width = width / Math.Max(1f, s)), 20f, reach, WaveTime).SetDelay(delay)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(ring, "modulate:a", 0f, WaveTime).SetDelay(delay);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }
}
