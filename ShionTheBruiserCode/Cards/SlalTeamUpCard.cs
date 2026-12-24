using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Character;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Ups initiated by Slal (see <see cref="TeamUpCard"/>).
/// </summary>
[Pool(typeof(SlalTheEndlessCardPool))]
public abstract class SlalTeamUpCard(int cost, CardType type, TargetType target, CardRarity rarity = CardRarity.Rare) :
    TeamUpCard(cost, type, target, rarity)
{
    public override CharacterModel InitiatorCharacter => ModelDb.Character<SlalTheEndless>();
    protected override string PortraitPlaceholder => "slal";

    /// <summary>For previews: Slal, from either side (the owner on the original, the Initiator on the Partner's copy).</summary>
    protected Creature Slal => (Initiator ?? Owner).Creature;
}
