using ShionTheBruiser.ShionTheBruiserCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Whenever you play a Fresh Idea, Confuse a random enemy X times (X = stacks; a new random enemy each time).
/// The Confusion's source is the Fresh Idea (Confuse = your Random + Focus).
/// </summary>
public class CryptedLore : SlalTheEndlessPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Confuse),
        HoverTipFactory.FromPower<Confusion>(),
    ];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not SlalFreshIdea freshIdea || freshIdea.Owner != Owner.Player || CombatState is null) return;

        Flash();
        for (var i = 0; i < Amount; i++)
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            var enemy = freshIdea.Owner.RunState.Rng.CombatTargets.NextItem(FieldExperiment.RandomTargets(CombatState.HittableEnemies));
            if (enemy is null) break;
            await SlalMechanicsHelper.Confuse(choiceContext, freshIdea, enemy);
        }
    }
}
