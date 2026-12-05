using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Monsters;

/// <summary>
/// Abby after mega evolving: the pet of <see cref="Relics.AbbyTheMegaAbsol"/>. Same as <see cref="AbbyMonster"/>
/// (still found by GetPet&lt;AbbyMonster&gt;), with the Mega Absol sprite (pixel art, stored at 2x, shown at 1.25x that) in Abby's scene, so
/// she lunges forward and back when she attacks like Abby does.
/// </summary>
public class MegaAbbyMonster : AbbyMonster
{
    private static string SpritePath => "monsters/mega_abby.png".ImagePath();

    /// <summary>Her feet in mega_abby.png (192x192): row 166, i.e. 70 px below the picture's center.</summary>
    private const float FeetBelowCenter = 166f - 192f / 2f;

    /// <summary>A little bigger than the picture's own size (she's a Mega).</summary>
    private const float Scale = 1.25f; //todo : choose value

    public override NCreatureVisuals? CreateCustomVisuals()
    {
        var visuals = AbbyVisuals.Create();
        if (visuals == null || AbbyVisuals.Sprite(visuals) is not { } sprite) return visuals;

        AbbyVisuals.UseStillTexture(sprite, ResourceLoader.Load<Texture2D>(SpritePath), Scale);
        // The picture faces left: she faces the enemies, like Abby
        sprite.FlipH = true;
        // Feet level with Abby's
        sprite.Position = new Vector2(sprite.Position.X, AbbyVisuals.FeetBelowCenter - FeetBelowCenter * Scale);
        return visuals;
    }
}
