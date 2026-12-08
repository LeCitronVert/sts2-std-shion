using ShionTheBruiser.ShionTheBruiserCode.Strife;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Grey challenge (on each player, since 2026-12-03): at the end of your turn (before the Hand is discarded), take
/// <see cref="DamagePerCard"/> damage (x stacks) for each card in your Hand. Blockable, and reduced by Rings (since 2026-12-08).
/// </summary>
public class GreyEmeraldChallenge : EmeraldChallengePower
{
    public const int DamagePerCard = 2;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Grey;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(DamagePerCard, ValueProp.Unpowered)];

    /// <summary>The damage the current Hand would deal (shown above the discard pile, <see cref="Visuals.GreyDiscardIndicatorPatch"/>).</summary>
    public int PendingDamage => Owner.Player is { } player
        ? (int)(DynamicVars.Damage.BaseValue * Amount * PileType.Hand.GetPile(player).Cards.Count)
        : 0;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.IsDead || Owner.Player is not { } player) return;

        var cards = PileType.Hand.GetPile(player).Cards.Count;
        if (cards == 0) return;

        Flash();
        await Rings.ChallengeDamage(Owner, () => CreatureCmd.Damage(choiceContext, Owner,
            DynamicVars.Damage.BaseValue * Amount * cards, ValueProp.Unpowered, null, null));
    }
}
