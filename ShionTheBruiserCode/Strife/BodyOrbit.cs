using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Helpers for emeralds circling around a creature's body (<see cref="EmeraldOrbit"/>'s "around" orbit and
/// <see cref="StrifeCutscene"/>). Visual only.
/// <list type="bullet">
/// <item>Two layers: one behind the body (first child of the visuals) and one in front (last child), so the far half of the
/// ring passes behind the character instead of over them.</item>
/// <item>The ring is centered on the body as it's drawn, not only on its hitbox (Bounds): modded characters' sprites are
/// often offset from their Bounds, and the Act 3 cutscene's "Dead" pose isn't where the standing hitbox is.</item>
/// </list>
/// </summary>
public static class BodyOrbit
{
    /// <summary>The front layer (returned) and its back layer, both at <paramref name="position"/> in the visuals' space.</summary>
    public static Node2D CreateLayers(NCreatureVisuals visuals, string name, Vector2 position, out Node2D back)
    {
        back = new Node2D { Name = name + "Back", Position = position };
        visuals.AddChild(back);
        visuals.MoveChild(back, 0);
        var front = new Node2D { Name = name, Position = position };
        visuals.AddChild(front);
        // The back layer goes with the front one
        var backLayer = back;
        front.TreeExiting += () =>
        {
            if (GodotObject.IsInstanceValid(backLayer)) backLayer.QueueFree();
        };
        return front;
    }

    /// <summary>Moves the sprite to the front or back layer when it crosses sides (both layers share the same position).</summary>
    public static void SetSide(Sprite2D sprite, Node2D front, Node2D back, bool inFront)
    {
        var layer = inFront ? front : back;
        if (!GodotObject.IsInstanceValid(layer) || sprite.GetParent() == layer) return;
        sprite.Reparent(layer, false);
    }

    /// <summary>
    /// The body's visible rectangle in the visuals' space (its current frame, trimmed to its opaque pixels), or the
    /// Bounds when the body isn't a plain sprite (Spine).
    /// </summary>
    public static Rect2 BodyRect(NCreatureVisuals visuals)
    {
        var bounds = new Rect2(visuals.Bounds.Position, visuals.Bounds.Size);
        try
        {
            if (visuals.GetCurrentBody() is not { } body || !GodotObject.IsInstanceValid(body) || !body.IsInsideTree()) return bounds;
            if (SpriteRect(body) is not { } local) return bounds;
            var rect = body.GetRelativeTransformToParent(visuals) * local;
            return rect.Size.X < 1f || rect.Size.Y < 1f ? bounds : rect;
        }
        catch (Exception)
        {
            return bounds;
        }
    }

    private static Rect2? SpriteRect(Node2D body)
    {
        Texture2D? texture;
        bool centered, flipH, flipV;
        Vector2 offset;
        switch (body)
        {
            case AnimatedSprite2D animated:
                texture = animated.SpriteFrames?.GetFrameTexture(animated.Animation, animated.Frame);
                centered = animated.Centered;
                offset = animated.Offset;
                flipH = animated.FlipH;
                flipV = animated.FlipV;
                break;
            case Sprite2D sprite:
                // Sheets and regions: the whole frame, untrimmed
                if (sprite.Hframes > 1 || sprite.Vframes > 1 || sprite.RegionEnabled) return sprite.GetRect();
                texture = sprite.Texture;
                centered = sprite.Centered;
                offset = sprite.Offset;
                flipH = sprite.FlipH;
                flipV = sprite.FlipV;
                break;
            default:
                return null;
        }
        if (texture == null) return null;

        var size = texture.GetSize();
        var used = UsedRect(texture) ?? new Rect2(Vector2.Zero, size);
        if (flipH) used.Position = new Vector2(size.X - used.End.X, used.Position.Y);
        if (flipV) used.Position = new Vector2(used.Position.X, size.Y - used.End.Y);
        var origin = (centered ? -size * 0.5f : Vector2.Zero) + offset;
        return new Rect2(origin + used.Position, used.Size);
    }

    /// <summary>The texture's opaque area (its frames are often padded), or null if its pixels can't be read.</summary>
    private static Rect2? UsedRect(Texture2D texture)
    {
        var image = texture.GetImage();
        if (image == null || image.IsEmpty()) return null;
        if (image.IsCompressed() && image.Decompress() != Error.Ok) return null;
        var used = image.GetUsedRect();
        return used.Size.X <= 0 || used.Size.Y <= 0 ? null : new Rect2(used.Position, used.Size);
    }
}
