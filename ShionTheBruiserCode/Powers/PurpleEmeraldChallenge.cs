using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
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

    /// <summary>
    /// Read-only (visuals): whether playing that card now would get it parried, or its current play is being parried.
    /// Only for Attacks in their owner's Hand or Play pile.
    /// </summary>
    public static bool WillParry(CardModel? card)
    {
        if (card is not { IsMutable: true, Type: CardType.Attack } || card.Pile?.Type is not (PileType.Hand or PileType.Play)) return false;
        if (card.Owner is not { } player || card.CombatState is not { } combatState || !CombatManager.Instance.IsInProgress) return false;
        var holder = combatState.Enemies.FirstOrDefault(e => e.IsAlive && e.HasPower<PurpleEmeraldChallenge>());
        if (holder?.GetPower<PurpleEmeraldChallenge>() is not { } challenge) return false;
        if (!States.TryGetValue(combatState, out var state)) return challenge.Amount > 0;
        if (state.Parrying.Contains(card)) return true;
        return !state.Immune.Contains(card) && state.ParriedThisTurn.GetValueOrDefault(player) < challenge.Amount;
    }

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

/// <summary>
/// Visual only: a dark veil (<see cref="VeilAlpha"/> black) and a big cross over the Attacks the Purple challenge would
/// parry (<see cref="PurpleEmeraldChallenge.WillParry"/>), drawn on top of the card. Checked every few frames.
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard._Ready))]
public static class PurpleParryCardOverlayPatch
{
    private const float VeilAlpha = 0.2f;
    private static readonly Color CrossColor = new(0.75f, 0.1f, 0.15f, 0.85f);
    private const float CrossWidth = 22f;
    /// <summary>How far the cross stays from the card's edges (fraction of its size).</summary>
    private const float CrossInset = 0.14f;
    private const float CornerRadius = 18f;
    private const int CheckEveryFrames = 6;

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        if (__instance.Body is not { } body || !GodotObject.IsInstanceValid(body)) return;
        // On the card node itself, last child: over the whole card (frame, text, affliction overlays)
        var overlay = new Control { Name = "PurpleParryOverlay", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        __instance.AddChild(overlay);
        overlay.Draw += () => DrawOverlay(overlay, body);

        var frame = 0;
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(overlay) || !GodotObject.IsInstanceValid(__instance)) return;
            if (++frame % CheckEveryFrames != 0) return;
            var show = PurpleEmeraldChallenge.WillParry(__instance.Model);
            if (show != overlay.Visible)
            {
                overlay.Visible = show;
                if (show && overlay.GetParent() is { } parent) parent.MoveChild(overlay, parent.GetChildCount() - 1);
            }
            // Follows the card body's animations (hover, drag)
            if (show) overlay.QueueRedraw();
        }

        // Cards are pooled: they leave and re-enter the tree, so the check follows the node in and out
        SceneTree? subscribed = null;
        void Subscribe()
        {
            if (subscribed != null || overlay.GetTree() is not { } tree) return;
            subscribed = tree;
            tree.ProcessFrame += Tick;
        }
        void Unsubscribe()
        {
            if (subscribed == null) return;
            subscribed.ProcessFrame -= Tick;
            subscribed = null;
        }
        overlay.TreeEntered += Subscribe;
        overlay.TreeExiting += Unsubscribe;
        if (overlay.IsInsideTree()) Subscribe();
    }

    private static void DrawOverlay(Control overlay, Control body)
    {
        if (!GodotObject.IsInstanceValid(body)) return;
        // The card's rectangle in the body's space (the body when it's sized, else the card's default size centered),
        // drawn through the body's transform relative to the overlay
        var rect = body.Size.X > 1f && body.Size.Y > 1f
            ? new Rect2(Vector2.Zero, body.Size)
            : new Rect2(-NCard.defaultSize * 0.5f, NCard.defaultSize);
        overlay.DrawSetTransformMatrix(overlay.GetGlobalTransform().AffineInverse() * body.GetGlobalTransform());
        overlay.DrawStyleBox(new StyleBoxFlat
        {
            BgColor = new Color(0f, 0f, 0f, VeilAlpha),
            CornerRadiusTopLeft = (int)CornerRadius, CornerRadiusTopRight = (int)CornerRadius,
            CornerRadiusBottomLeft = (int)CornerRadius, CornerRadiusBottomRight = (int)CornerRadius,
        }, rect);
        var inset = rect.Size * CrossInset;
        var topLeft = rect.Position + inset;
        var bottomRight = rect.End - inset;
        overlay.DrawLine(topLeft, bottomRight, CrossColor, CrossWidth, true);
        overlay.DrawLine(new Vector2(bottomRight.X, topLeft.Y), new Vector2(topLeft.X, bottomRight.Y), CrossColor, CrossWidth, true);
    }
}
