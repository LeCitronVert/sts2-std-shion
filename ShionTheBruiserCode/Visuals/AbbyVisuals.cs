using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Abby's scene (scenes/abby_monster.tscn), shared by the pet (<see cref="Monsters.AbbyMonster"/>), Mega Abby
/// (<see cref="Monsters.MegaAbbyMonster"/>) and Shadow Abby (<see cref="Monsters.ShadowAbby"/>).
/// The scene's sprite (%Visuals, 130x126 frames at <see cref="SceneScale"/>, facing right) is centered on the creature's
/// origin, at x = <see cref="RestX"/>; its AnimationPlayer's "attack" lunges forward (+100 x) and back.
/// The animations are shared by every instance of the scene: <see cref="RemapX"/> gives the instance its own copies.
/// </summary>
public static class AbbyVisuals
{
    public const float RestX = 50f;
    /// <summary>Shadow Abby's: mirrored, and centered on her spot.</summary>
    public const float ShadowRestX = 0f;
    private const float SceneScale = 1.3174603f;
    private const float FrameHeight = 126f;

    /// <summary>Abby's feet, below the sprite's center (her frames go down to their bottom edge).</summary>
    public const float FeetBelowCenter = FrameHeight * SceneScale / 2f;

    private const float IntentGap = 70f;

    public static NCreatureVisuals? Create() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(Path.Join(MainFile.ResPath, "scenes", "abby_monster.tscn"));

    public static AnimatedSprite2D? Sprite(NCreatureVisuals visuals) => visuals.GetNodeOrNull<AnimatedSprite2D>("%Visuals");

    /// <summary>Replaces Abby's frames by a single still picture (same lunge, same placement rules).</summary>
    public static void UseStillTexture(AnimatedSprite2D sprite, Texture2D texture, float scale)
    {
        var frames = new SpriteFrames();
        frames.AddFrame("default", texture);
        sprite.SpriteFrames = frames;
        sprite.Scale = new Vector2(scale, scale);
        sprite.Play("default");
    }

    /// <summary>
    /// This instance's animations with every x key remapped (the rest position and the lunge's direction).
    /// </summary>
    public static void RemapX(AnimatedSprite2D sprite, Func<float, float> map)
    {
        var player = sprite.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        if (player == null || !player.HasAnimationLibrary("")) return;

        var shared = player.GetAnimationLibrary("");
        var own = new AnimationLibrary();
        foreach (var name in shared.GetAnimationList())
        {
            var animation = (Animation)shared.GetAnimation(name).Duplicate();
            for (var track = 0; track < animation.GetTrackCount(); track++)
            {
                if (!animation.TrackGetPath(track).ToString().EndsWith("position:x")) continue;
                for (var key = 0; key < animation.TrackGetKeyCount(track); key++)
                {
                    animation.TrackSetKeyValue(track, key, map(animation.TrackGetKeyValue(track, key).AsSingle()));
                }
            }
            own.AddAnimation(name, animation);
        }
        player.RemoveAnimationLibrary("");
        player.AddAnimationLibrary("", own);
        sprite.Position = new Vector2(map(sprite.Position.X), sprite.Position.Y);
    }

    /// <summary>
    /// Stands her on the creature's origin like a regular monster (the scene centers her on it): the sprite, her
    /// Bounds and the markers generated from them (intent, center).
    /// </summary>
    public static void StandOnGround(NCreatureVisuals visuals, AnimatedSprite2D sprite)
    {
        sprite.Position = new Vector2(sprite.Position.X, -FeetBelowCenter);
        var height = FeetBelowCenter * 2f;
        var width = 130f * SceneScale;
        var left = sprite.Position.X - width / 2f;

        if ((visuals.GetNodeOrNull<Control>("%Bounds") ?? visuals.GetNodeOrNull<Control>("Bounds")) is { } bounds)
        {
            bounds.Position = new Vector2(left, -height);
            bounds.Size = new Vector2(width, height);
        }
        if ((visuals.GetNodeOrNull<Marker2D>("%IntentPos") ?? visuals.GetNodeOrNull<Marker2D>("IntentPos")) is { } intent)
            intent.Position = new Vector2(sprite.Position.X, -height - IntentGap);
        if (visuals.GetNodeOrNull<Marker2D>("%CenterPos") is { } center)
            center.Position = new Vector2(sprite.Position.X, -height * 0.4f);
    }
}
