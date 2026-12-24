using ShionTheBruiser.ShionTheBruiserCode.Helper;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// At the start of your turn, deal X damage to a random enemy for each Star you have.
/// </summary>
public class HyperDestructiveBouncingBall : FryTheCommanderPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Owner.CombatState is null) return;
        var stars = player.PlayerCombatState?.Stars ?? 0;
        if (stars <= 0) return;

        Flash();
        for (var i = 0; i < stars; i++)
        {
            var enemies = Owner.CombatState.HittableEnemies.ToList();
            var target = player.RunState.Rng.CombatTargets.NextItem(FieldExperiment.RandomTargets(enemies));
            if (target is null) break;
            await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner, null, null);
        }
    }
}
