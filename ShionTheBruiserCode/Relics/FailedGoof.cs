using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Chaos Lesson event, Slal. Whenever you play a Form Power, confuse a random enemy instead: the card is played but its own
/// effect is replaced (<see cref="PurpleParryPatch"/>), and Slal doesn't shapeshift.
/// </summary>
[Pool(typeof(EventRelicPool))]
public class FailedGoof : SlalTheEndlessRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Confuse),
        HoverTipFactory.FromPower<Confusion>(),
    ];

    /// <summary>The player's, if it replaces that card's effect.</summary>
    public static FailedGoof? Replacing(CardModel card) =>
        SlalMechanicsHelper.IsFormPower(card) && card.Owner.GetRelic<FailedGoof>() is { IsMelted: false } relic ? relic : null;

    public async Task Confuse(PlayerChoiceContext choiceContext, CardModel card)
    {
        Flash();
        if (card.CombatState is not { } combat) return;
        var targets = FieldExperiment.RandomTargets(combat.HittableEnemies).ToList();
        if (targets.Count == 0) return;
        if (Owner.RunState.Rng.CombatTargets.NextItem(targets) is { } target)
            await SlalMechanicsHelper.Confuse(choiceContext, card, target);
    }
}
