using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Singletons;

/// <summary>
/// Applies the Emerald Challenges already won this run (<see cref="ChaosEmeraldHelper.WonChallenges"/>) at the start of
/// every Elite fight. The ones not won yet are applied by their <see cref="Cards.SpecialStage"/> card.
/// </summary>
public class EmeraldChallengeSingleton() : CustomSingletonModel(HookType.Combat)
{
    public override async Task BeforeCombatStart()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combatState
            || combatState.Encounter?.RoomType != RoomType.Elite) return;

        var choiceContext = new BlockingPlayerChoiceContext();
        foreach (var player in combatState.Players.ToList())
        {
            foreach (var color in ChaosEmeraldHelper.AllColors)
            {
                var stacks = ChaosEmeraldHelper.WonChallengeStacks(player, color);
                for (var i = 0; i < stacks; i++)
                {
                    await ChaosEmeraldHelper.ApplyChallenge(color, combatState, player, choiceContext);
                }
            }
        }
    }
}
