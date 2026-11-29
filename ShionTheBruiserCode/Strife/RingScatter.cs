using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Visual only: when a creature loses Rings, spinning rings (images/ui/ring_spin.png, 8 frames from the Knuckles' Chaotix
/// sheet) burst out of it, Sonic-style: spread evenly over the 180° above the creature, then they fall, blink and vanish
/// with a sparkle (ring_sparkle.png). The more Rings lost, the more fly (up to <see cref="MaxRings"/>, in up to two
/// rings of different speeds like the games).
/// </summary>
public static class RingScatter
{
    private static readonly string SpinPath = "ui/ring_spin.png".ImagePath();
    private static readonly string SparklePath = "ui/ring_sparkle.png".ImagePath();

    private const int Frames = 8;
    private const int MaxRings = 32;
    /// <summary>Per inner circle; the rest go in a slower outer circle.</summary>
    private const int RingsPerCircle = 16;
    private const float RingScale = 3f;
    private const float FastSpeed = 900f;
    private const float SlowSpeed = 560f;
    private const float Gravity = 1500f;
    private const float Lifetime = 1.4f;
    private const float BlinkFrom = 0.9f;
    private const float FramesPerSecond = 16f;

    public static void Play(Creature creature, int lost)
    {
        if (lost <= 0 || TestMode.IsOn) return;
        Callable.From(() => Spawn(creature, Math.Min(lost, MaxRings))).CallDeferred();
    }

    private static void Spawn(Creature creature, int count)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container || !GodotObject.IsInstanceValid(container)) return;
        if (!ResourceLoader.Exists(SpinPath)) return;
        var node = creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals) || !visuals.IsInsideTree()) return;

        var spin = GD.Load<Texture2D>(SpinPath);
        var sparkle = ResourceLoader.Exists(SparklePath) ? GD.Load<Texture2D>(SparklePath) : null;
        var origin = visuals.Bounds.GetGlobalRect().GetCenter();
        var floor = visuals.Bounds.GetGlobalRect().End.Y;

        var inner = Math.Min(count, RingsPerCircle);
        var outer = count - inner;
        for (var i = 0; i < count; i++)
        {
            var inFirst = i < inner;
            var n = inFirst ? inner : outer;
            var k = inFirst ? i : i - inner;
            // Evenly over the upper half: from the left (180°) to the right (0°)
            var t = n == 1 ? 0.5f : k / (float)(n - 1);
            var angle = Mathf.Pi + t * Mathf.Pi;
            var speed = inFirst ? FastSpeed : SlowSpeed;
            var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * (float)GD.RandRange(0.85, 1.1);
            Launch(container, spin, sparkle, origin, velocity, floor, (float)GD.RandRange(0, Frames));
        }
    }

    private static void Launch(Node container, Texture2D spin, Texture2D? sparkle, Vector2 at, Vector2 velocity, float floor, float frameOffset)
    {
        var sprite = new Sprite2D
        {
            Texture = spin,
            Hframes = Frames,
            Scale = Vector2.One * RingScale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        container.AddChild(sprite);
        sprite.GlobalPosition = at;

        var tree = sprite.GetTree();
        var time = 0f;
        var position = at;
        var bounced = false;
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(sprite))
            {
                tree.ProcessFrame -= Tick;
                return;
            }
            var dt = (float)sprite.GetProcessDeltaTime();
            time += dt;
            velocity.Y += Gravity * dt;
            position += velocity * dt;
            // One bounce on the creature's "floor", like the games
            if (!bounced && velocity.Y > 0 && position.Y > floor)
            {
                bounced = true;
                position.Y = floor;
                velocity.Y *= -0.55f;
                velocity.X *= 0.8f;
            }
            sprite.GlobalPosition = position;
            sprite.Frame = (int)(frameOffset + time * FramesPerSecond) % Frames;
            if (time >= BlinkFrom * Lifetime) sprite.Visible = (int)(time * 20f) % 2 == 0;
            if (time < Lifetime) return;

            tree.ProcessFrame -= Tick;
            if (sparkle == null)
            {
                sprite.QueueFree();
                return;
            }
            // Vanishes with a little sparkle
            sprite.Hframes = 1;
            sprite.Frame = 0;
            sprite.Texture = sparkle;
            sprite.Visible = true;
            var fade = sprite.CreateTween();
            fade.TweenProperty(sprite, "modulate:a", 0f, 0.2f);
            fade.TweenCallback(Callable.From(sprite.QueueFree));
        }
        tree.ProcessFrame += Tick;
    }
}
