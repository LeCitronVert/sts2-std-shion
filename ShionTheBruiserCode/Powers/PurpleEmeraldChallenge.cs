using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Purple challenge (on each enemy, since 2026-12-01): parry the first (stacks) Attack each player plays each turn. A
/// parried Attack is still played (energy spent, played hooks, result pile) but its own effect is skipped
/// (<see cref="PurpleParryPatch"/>), and that card can't be parried again this combat.
/// The parry is shared by the whole enemy side: only the first living enemy holding the challenge counts (its stacks), so
/// several holders don't parry several attacks.
/// </summary>
public class PurpleEmeraldChallenge : EmeraldChallengePower
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Purple;

    /// <summary>Parries of the current fight (kept when the holder that counts dies).</summary>
    private sealed class ParryState
    {
        public readonly Dictionary<Player, int> ParriedThisTurn = [];
        /// <summary>Cards already parried once this combat.</summary>
        public readonly HashSet<CardModel> Immune = [];
        /// <summary>Cards whose current play (and its replays) is being parried.</summary>
        public readonly HashSet<CardModel> Parrying = [];
    }

    private static readonly ConditionalWeakTable<ICombatState, ParryState> States = new();

    private bool IsPrimary => Owner.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive && e.HasPower<PurpleEmeraldChallenge>()) == Owner;

    /// <summary>Whether that card's current play is parried (its OnPlay is skipped). Set in BeforeCardPlayed, so it's the same on every client.</summary>
    public static bool IsParrying(CardModel card) =>
        card.CombatState is { } combatState && States.TryGetValue(combatState, out var state) && state.Parrying.Contains(card);

    // Enemies summoned mid-fight are bound too. Only the first enemy holding the challenge passes it on.
    public override async Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (!creature.IsEnemy || creature.HasPower<PurpleEmeraldChallenge>()) return;
        if (CombatState.Enemies.FirstOrDefault(e => e.HasPower<PurpleEmeraldChallenge>()) != Owner) return;
        await PowerCmd.Apply<PurpleEmeraldChallenge>(new BlockingPlayerChoiceContext(), creature, Amount, null, null);
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        // Replays of the same series keep the first play's verdict
        if (!cardPlay.IsFirstInSeries || !IsPrimary || Owner.CombatState is not { } combatState) return Task.CompletedTask;
        var card = cardPlay.Card;
        var state = States.GetOrCreateValue(combatState);
        state.Parrying.Remove(card);
        if (card.Type != CardType.Attack || card.Owner is not { } player || state.Immune.Contains(card)) return Task.CompletedTask;
        if (state.ParriedThisTurn.GetValueOrDefault(player) >= Amount) return Task.CompletedTask;

        state.ParriedThisTurn[player] = state.ParriedThisTurn.GetValueOrDefault(player) + 1;
        state.Immune.Add(card);
        state.Parrying.Add(card);
        Flash();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && States.TryGetValue(combatState, out var state))
        {
            state.ParriedThisTurn.Clear();
            state.Parrying.Clear();
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Skips a parried card's own effect (<see cref="PurpleEmeraldChallenge"/>): in CardModel.OnPlayWrapper, the call to
/// OnPlay goes through <see cref="PlayOrParry"/> instead. Everything else of the play (energy, hooks, result pile) is kept.
/// </summary>
[HarmonyPatch]
public static class PurpleParryPatch
{
    private static readonly System.Reflection.MethodInfo OnPlayMethod =
        AccessTools.Method(typeof(CardModel), "OnPlay", [typeof(PlayerChoiceContext), typeof(CardPlay)]);

    private static readonly Func<CardModel, PlayerChoiceContext, CardPlay, Task> OnPlay =
        AccessTools.MethodDelegate<Func<CardModel, PlayerChoiceContext, CardPlay, Task>>(OnPlayMethod, virtualCall: true);

    public static System.Reflection.MethodBase TargetMethod() =>
        AccessTools.AsyncMoveNext(AccessTools.Method(typeof(CardModel), nameof(CardModel.OnPlayWrapper)));

    public static Task PlayOrParry(CardModel card, PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PurpleEmeraldChallenge.IsParrying(card) ? Task.CompletedTask : OnPlay(card, choiceContext, cardPlay);

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var replacement = AccessTools.Method(typeof(PurpleParryPatch), nameof(PlayOrParry));
        var found = false;
        foreach (var instruction in instructions)
        {
            if (!found && (instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call)
                       && instruction.operand is System.Reflection.MethodInfo method && method == OnPlayMethod)
            {
                found = true;
                yield return new CodeInstruction(OpCodes.Call, replacement).WithLabels(instruction.labels).WithBlocks(instruction.blocks);
                continue;
            }
            yield return instruction;
        }
        if (!found) MainFile.Logger.Error("PurpleParryPatch: CardModel.OnPlay call not found, parries won't skip effects.");
    }
}
