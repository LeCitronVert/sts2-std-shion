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
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Purple challenge (on each enemy, since 2026-12-01): parry the first (stacks) Attack each player plays each turn. A
/// parried Attack is still played (energy spent, played hooks, result pile) but its own effect is skipped
/// (<see cref="PurpleParryPatch"/>), and that card (and any copy of it, e.g. Music Box's) can't be parried again this combat.
/// The parry is shared by the whole enemy side: only the first living enemy holding the challenge counts (its stacks), so
/// several holders don't parry several attacks.
/// </summary>
public class PurpleEmeraldChallenge : EmeraldChallengePower
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Purple;

    /// <summary>Parries of the current fight (kept when the holder that counts dies).</summary>
    private sealed class ParryState
    {
        /// <summary>The round <see cref="ParriedThisTurn"/> and <see cref="Parrying"/> belong to (older ones count as empty).</summary>
        public int Round = -1;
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
        card.CombatState is { } combatState && States.TryGetValue(combatState, out var state)
        && state.Round == combatState.RoundNumber && state.Parrying.Contains(card);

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
        // A new round: last round's parries don't count (reset for real on the next play)
        var current = state.Round == combatState.RoundNumber;
        if (current && state.Parrying.Contains(card)) return true;
        var parried = current ? state.ParriedThisTurn.GetValueOrDefault(player) : 0;
        return !IsImmune(state, card) && parried < challenge.Amount;
    }

    /// <summary>
    /// Already parried this combat: the card itself or what it's a copy of (Music Box and other clones of a parried
    /// Attack aren't parried again).
    /// </summary>
    private static bool IsImmune(ParryState state, CardModel card)
    {
        for (var c = card; c != null; c = c.CloneOf)
        {
            if (state.Immune.Contains(c)) return true;
        }
        return false;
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
        // Per round, not on a turn-start hook: the hook's combat state isn't always the instance the parries are kept on
        if (state.Round != combatState.RoundNumber)
        {
            state.Round = combatState.RoundNumber;
            state.ParriedThisTurn.Clear();
            state.Parrying.Clear();
        }
        state.Parrying.Remove(card);
        if (card.Type != CardType.Attack || card.Owner is not { } player || IsImmune(state, card)) return Task.CompletedTask;
        if (state.ParriedThisTurn.GetValueOrDefault(player) >= Amount) return Task.CompletedTask;

        state.ParriedThisTurn[player] = state.ParriedThisTurn.GetValueOrDefault(player) + 1;
        state.Immune.Add(card);
        state.Parrying.Add(card);
        Flash();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Skips a parried card's own effect (<see cref="PurpleEmeraldChallenge"/>): in CardModel.OnPlayWrapper, the call to
/// OnPlay goes through <see cref="PlayOrParry"/> instead. Everything else of the play (energy, hooks, result pile) is kept.
/// The parry plays its visuals instead of the effect (<see cref="EmeraldChallengeVfx.PlayParry"/>).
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
        PurpleEmeraldChallenge.IsParrying(card) ? EmeraldChallengeVfx.PlayParry(card, cardPlay) : OnPlay(card, choiceContext, cardPlay);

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
/// parry (<see cref="PurpleEmeraldChallenge.WillParry"/>), on top of the whole card.
/// Card nodes are pooled, and the pool disconnects every signal of a card and its children when it takes it back
/// (NodePool.DisconnectIncomingAndOutgoingSignals). So the overlay uses no signals: it's built from plain nodes (no Draw
/// callback), and one tree-wide per-frame loop (not connected to the card) updates every card's overlay.
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard._Ready))]
public static class PurpleParryCardOverlayPatch
{
    private const float VeilAlpha = 0.2f;
    private static readonly Color CrossColor = new(0.75f, 0.1f, 0.15f, 0.85f);
    private const float CrossWidth = 22f;
    /// <summary>How far the cross stays from the card's edges (fraction of its size).</summary>
    private const float CrossInset = 0.14f;
    private const int CornerRadius = 18;
    private const int CheckEveryFrames = 4;
    private const string OverlayName = "PurpleParryOverlay";

    private static readonly List<(WeakReference<NCard> Card, WeakReference<Node2D> Overlay)> Overlays = [];
    private static SceneTree? _tree;
    private static int _frame;

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        if (__instance.Body is not { } body || !GodotObject.IsInstanceValid(body)) return;
        if (__instance.GetNodeOrNull(OverlayName) != null) return;
        var overlay = CreateOverlay(body);
        __instance.AddChild(overlay);
        Overlays.Add((new WeakReference<NCard>(__instance), new WeakReference<Node2D>(overlay)));

        if (_tree == null && __instance.GetTree() is { } tree)
        {
            _tree = tree;
            tree.ProcessFrame += Tick;
        }
    }

    private static void Tick()
    {
        if (++_frame % CheckEveryFrames != 0) return;
        for (var i = Overlays.Count - 1; i >= 0; i--)
        {
            var (cardRef, overlayRef) = Overlays[i];
            if (!cardRef.TryGetTarget(out var card) || !overlayRef.TryGetTarget(out var overlay)
                || !GodotObject.IsInstanceValid(card) || !GodotObject.IsInstanceValid(overlay))
            {
                Overlays.RemoveAt(i);
                continue;
            }
            if (!card.IsInsideTree())
            {
                overlay.Visible = false;
                continue;
            }
            var show = false;
            try { show = PurpleEmeraldChallenge.WillParry(card.Model); }
            catch (Exception) { /* a card mid-transition (no owner / combat yet): no overlay */ }
            if (show != overlay.Visible)
            {
                overlay.Visible = show;
                if (show && overlay.GetParent() is { } parent) parent.MoveChild(overlay, parent.GetChildCount() - 1);
            }
            if (!show || card.Body is not { } body || !GodotObject.IsInstanceValid(body)) continue;
            // Lined up with the card body, whatever its animation (hover, drag)
            overlay.Transform = card.GetGlobalTransform().AffineInverse() * body.GetGlobalTransform();
        }
    }

    /// <summary>The veil and the cross, in the body's space: the body's rect when it's sized, else the card's default size centered.</summary>
    private static Node2D CreateOverlay(Control body)
    {
        var rect = body.Size.X > 1f && body.Size.Y > 1f
            ? new Rect2(Vector2.Zero, body.Size)
            : new Rect2(-NCard.defaultSize * 0.5f, NCard.defaultSize);
        var overlay = new Node2D { Name = OverlayName, Visible = false };

        var veil = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = rect.Position, Size = rect.Size };
        veil.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0f, 0f, 0f, VeilAlpha),
            CornerRadiusTopLeft = CornerRadius, CornerRadiusTopRight = CornerRadius,
            CornerRadiusBottomLeft = CornerRadius, CornerRadiusBottomRight = CornerRadius,
        });
        overlay.AddChild(veil);

        var inset = rect.Size * CrossInset;
        var topLeft = rect.Position + inset;
        var bottomRight = rect.End - inset;
        overlay.AddChild(new Line2D { Points = [topLeft, bottomRight], Width = CrossWidth, DefaultColor = CrossColor, Antialiased = true });
        overlay.AddChild(new Line2D
        {
            Points = [new Vector2(bottomRight.X, topLeft.Y), new Vector2(topLeft.X, bottomRight.Y)],
            Width = CrossWidth, DefaultColor = CrossColor, Antialiased = true,
        });
        return overlay;
    }
}
