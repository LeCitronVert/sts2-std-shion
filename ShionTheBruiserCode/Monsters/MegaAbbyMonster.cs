using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Monsters;

/// <summary>
/// Abby after mega evolving: the pet of <see cref="Relics.AbbyTheMegaAbsol"/>. Same as <see cref="AbbyMonster"/>
/// (still found by GetPet&lt;AbbyMonster&gt;), with the Mega Absol sprite (pixel art, stored at 2x).
/// </summary>
public class MegaAbbyMonster : AbbyMonster
{
    private static string SpritePath => "monsters/mega_abby.png".ImagePath();

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromResource(SpritePath);
}
