using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Critical;

/// <summary>
/// Abstract base class for any relic that contributes to the Critical Damage
/// system (by implementing one or more of <see cref="ICritHitRateContributor"/>,
/// <see cref="ICritAttackRateContributor"/>, <see cref="IMinCritHitRateContributor"/>,
/// or <see cref="IMinCritAttackRateContributor"/>).
///
/// Automatically applies <see cref="Powers.ShionCritTrackerPower"/> to the
/// relic owner's creature at the start of every combat. This means the crit
/// mechanic activates for <em>any</em> character who holds this relic —
/// not just Shion.
///
/// This class intentionally does NOT carry a <c>[Pool]</c> attribute. Subclasses
/// should add <c>[Pool(typeof(...))]</c> themselves to control which character's
/// relic pool they appear in. Shion-specific crit relics should additionally
/// extend or annotate with <c>[Pool(typeof(ShionTheBruiserRelicPool))]</c>.
///
/// Image paths follow the same id-based convention as <c>ShionTheBruiserRelic</c>
/// (relics/&lt;id&gt;.png, relics/&lt;id&gt;_outline.png, relics/big/&lt;id&gt;.png).
/// </summary>
[Pool(typeof(ShionTheBruiserRelicPool))]
public abstract class CritContributorRelic : CustomRelicModel
{
    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();

    protected override string PackedIconOutlinePath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();

    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();

    /// <summary>
    /// Ensures the <see cref="ShionCritTrackerPower"/> is on the owner's
    /// creature before any turn begins. Uses <c>StackType.Single</c> semantics
    /// so that multiple contributors sharing an owner only apply one instance.
    /// </summary>
    public override async Task BeforeCombatStart()
    {
        if (!Owner.Creature.HasPower<ShionCritTrackerPower>())
        {
            await PowerCmd.Apply<ShionCritTrackerPower>(
                new ThrowingPlayerChoiceContext(),
                Owner.Creature,
                amount: 1m,
                applier: Owner.Creature,
                cardSource: null);
        }
    }
}

