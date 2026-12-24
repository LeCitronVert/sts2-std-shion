using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Implemented by models that want to react to Fry's mechanics.
/// </summary>
public interface IFryListener
{
    /// <summary>Called when a Requested counter reaches 0, before its effect triggers.</summary>
    Task AfterRequestCounterReachedZero(PlayerChoiceContext choiceContext, Requested request) => Task.CompletedTask;

    /// <summary>Called each time a Requested counter ticks down (including the tick that brings it to 0).</summary>
    Task AfterRequestCounterTicked(PlayerChoiceContext choiceContext, Requested request) => Task.CompletedTask;

    /// <summary>Called whenever a player increases the Star cost of one of their cards by X (Overheating).</summary>
    Task AfterStarCostIncreased(PlayerChoiceContext choiceContext, CardModel card, int amount) => Task.CompletedTask;
}

public static class FryMechanicsHelper
{
    // ── Bad Faith / Damage Debt / Refuse ────────────────────────────────────

    /// <summary>
    /// True while Damage Debt is being paid, so that this HP loss isn't turned into Damage Debt again by Bad Faith.
    /// </summary>
    public static bool IsPayingDebt { get; private set; }

    public static int GetDamageDebt(Creature creature) => creature.GetPowerAmount<DamageDebt>();

    /// <summary>
    /// Decoy Trial: Argue and Refuse also benefit ALL other players.
    /// </summary>
    private static IEnumerable<Creature> GetBeneficiaries(Creature creature, CardModel? source)
    {
        yield return creature;
        if (source is null || !creature.HasPower<DecoyTrial>() || creature.CombatState is null) yield break;

        foreach (var ally in creature.CombatState.GetTeammatesOf(creature).Where(c => c.IsPlayer && c.IsAlive && c != creature).ToList())
        {
            yield return ally;
        }
    }

    public static async Task GainBadFaith(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<BadFaith>(choiceContext, creature, amount, creature, source);
    }

    /// <summary>
    /// Argue X: lose up to X Damage Debt, and gain the rest of X as Bad Faith.
    /// With Decoy Trial, ALL other players Argue X too (each against their own Damage Debt).
    /// </summary>
    public static async Task Argue(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source)
    {
        if (amount <= 0) return;
        foreach (var target in GetBeneficiaries(creature, source).ToList())
        {
            var debtLoss = Math.Min(amount, GetDamageDebt(target));
            await LoseDamageDebt(choiceContext, target, debtLoss, source);
            await GainBadFaith(choiceContext, target, amount - debtLoss, source);
        }
    }

    /// <summary>The Damage Debt Argue X would remove right now (for previews).</summary>
    public static decimal ArgueDebtLoss(Creature creature, decimal amount) => Math.Max(0, Math.Min(amount, GetDamageDebt(creature)));

    public static async Task Refuse(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source)
    {
        if (amount <= 0) return;
        foreach (var target in GetBeneficiaries(creature, source).ToList())
        {
            await PowerCmd.Apply<Refuse>(choiceContext, target, amount, creature, source);
        }
    }

    public static async Task LoseDamageDebt(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source)
    {
        if (amount <= 0) return;
        var debt = creature.GetPower<DamageDebt>();
        if (debt is null) return;

        if (amount >= debt.Amount)
        {
            await PowerCmd.Remove(debt);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, debt, -amount, creature, source);
        }
    }

    public static Task LoseHalfDamageDebt(PlayerChoiceContext choiceContext, Creature creature, CardModel? source)
    {
        return LoseDamageDebt(choiceContext, creature, GetDamageDebt(creature) / 2, source);
    }

    public static Task RemoveDamageDebt(PlayerChoiceContext choiceContext, Creature creature, CardModel? source)
    {
        return LoseDamageDebt(choiceContext, creature, GetDamageDebt(creature), source);
    }

    /// <summary>
    /// Loses HP equal to the Damage Debt, without being caught again by Bad Faith.
    /// </summary>
    public static async Task PayDebt(PlayerChoiceContext choiceContext, Creature creature, decimal amount)
    {
        if (amount <= 0) return;

        var previous = IsPayingDebt;
        IsPayingDebt = true;
        try
        {
            await CreatureCmd.Damage(choiceContext, creature, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        }
        finally
        {
            IsPayingDebt = previous;
        }
    }

    // ── Request ─────────────────────────────────────────────────────────────

    public static IReadOnlyList<Requested> GetRequests(Creature creature)
    {
        return creature.Powers.OfType<Requested>().ToList();
    }

    /// <summary>
    /// Request X: the effect triggers at the start of your turn in X turns (immediately if X is 0 or less).
    /// <paramref name="preview"/> is what it does, for display only (the Valkyrs who come, the Request forecast).
    /// </summary>
    public static Task Request(PlayerChoiceContext choiceContext, CardModel card, int turns, RequestPreview preview,
        Func<PlayerChoiceContext, Task> effect)
    {
        return Request(choiceContext, card, [turns], preview, effect);
    }

    /// <summary>
    /// Request X, Y and Z: one Requested counter per number, each triggering the effect when it reaches 0.
    /// Strategies Manual triggers once per Request (not per counter).
    /// </summary>
    public static async Task Request(PlayerChoiceContext choiceContext, CardModel card, IReadOnlyList<int> turns, RequestPreview preview,
        Func<PlayerChoiceContext, Task> effect, int repeats = 1)
    {
        var creature = card.Owner.Creature;
        var manual = card.Owner.GetRelic<StrategiesManual>();
        if (manual is not null) await manual.OnRequest(choiceContext);

        foreach (var t in turns)
        {
            if (creature.IsDead) return;
            if (t <= 0)
            {
                if (!await PowerfulAndHelpless.TryReplaceRequest(choiceContext, creature))
                {
                    await ResolveRequestEffect(choiceContext, creature, preview, effect);
                }
                continue;
            }

            var request = (Requested)ModelDb.Power<Requested>().ToMutable();
            request.Setup(card, effect, preview, repeats);
            await PowerCmd.Apply(choiceContext, request, creature, t, creature, card);
        }
    }

    /// <summary>The Valkyrs come (<see cref="ValkyrVisuals"/>), then the Request's effect triggers.</summary>
    public static async Task ResolveRequestEffect(PlayerChoiceContext choiceContext, Creature owner, RequestPreview preview,
        Func<PlayerChoiceContext, Task> effect)
    {
        var visit = await ValkyrVisuals.Arrive(owner, preview);
        try
        {
            await effect(choiceContext);
        }
        finally
        {
            // Visual only: always sent off, even if the effect throws
            ValkyrVisuals.Leave(visit);
        }
    }

    /// <summary>
    /// Decrease ALL your Requested counters by X. Counters reaching 0 trigger immediately.
    /// </summary>
    public static async Task DecreaseAllRequests(PlayerChoiceContext choiceContext, Creature creature, int amount)
    {
        foreach (var request in GetRequests(creature))
        {
            await request.Advance(choiceContext, amount);
        }
    }

    /// <summary>Increase ALL your Requested counters by X.</summary>
    public static async Task IncreaseAllRequests(PlayerChoiceContext choiceContext, Creature creature, int amount)
    {
        foreach (var request in GetRequests(creature))
        {
            await request.Delay(choiceContext, amount);
        }
    }

        /// <summary>Hurry up: reduce ALL your Requested counters by 1.</summary>
    public static Task HurryUp(PlayerChoiceContext choiceContext, Creature creature) => DecreaseAllRequests(choiceContext, creature, 1);

    // ── Valkyr Strike / Valkyr Block ────────────────────────────────────────

    /// <summary>Valkyr Strike: the Valkyrs deal 6 damage to ALL enemies (plus Recon).</summary>
    public const int ValkyrStrikeDamage = 6;

    /// <summary>Valkyr Block: the Valkyrs grant 5 Block (plus Recon).</summary>
    public const int ValkyrBlockAmount = 5;

    /// <summary>What one Valkyr Strike deals (or heals, with Healing Winds) right now. Pure read, for previews.</summary>
    public static int ValkyrStrikeAmount(Creature owner) => ValkyrStrikeDamage + GetRecon(owner);

    /// <summary>What one Valkyr Block grants right now. Pure read, for previews.</summary>
    public static int ValkyrBlockTotal(Creature owner) => ValkyrBlockAmount + GetRecon(owner);

    /// <summary>
    /// "Request a Valkyr Strike in X, Y and Z turns": one Requested counter per number, each resolving
    /// <paramref name="strikes"/> Valkyr Strikes ("Request 2 Valkyr Strikes in 3 turns").
    /// </summary>
    public static Task RequestValkyrStrikes(PlayerChoiceContext choiceContext, CardModel card, IReadOnlyList<int> turns, int strikes = 1)
    {
        var owner = card.Owner.Creature;
        return Request(choiceContext, card, turns,
            RequestPreview.Of(RequestKind.Attack, RequestEntry.Damage(() => ValkyrStrikeAmount(owner), strikes)),
            async ctx =>
            {
                for (var i = 0; i < strikes && owner.IsAlive; i++)
                {
                    await ValkyrStrike(ctx, owner);
                }
            }, strikes);
    }

    /// <summary>"Request a Valkyr Block in X, Y and Z turns" (<paramref name="blocks"/> Valkyr Blocks per counter).</summary>
    public static Task RequestValkyrBlocks(PlayerChoiceContext choiceContext, CardModel card, IReadOnlyList<int> turns, int blocks = 1)
    {
        var owner = card.Owner.Creature;
        return Request(choiceContext, card, turns,
            RequestPreview.Of(RequestKind.Block, RequestEntry.Block(() => ValkyrBlockTotal(owner) * blocks)),
            async ctx =>
            {
                for (var i = 0; i < blocks && owner.IsAlive; i++)
                {
                    await ValkyrBlock(owner);
                }
            }, blocks);
    }

    /// <summary>
    /// One Valkyr Strike: the Valkyrs deal 6 (+ Recon) damage to ALL enemies.
    /// With Healing Winds, it heals EVERY player by that amount instead (and uses up one Healing Winds).
    /// </summary>
    public static async Task ValkyrStrike(PlayerChoiceContext choiceContext, Creature owner)
    {
        if (owner.CombatState is not { } combatState) return;

        if (owner.GetPower<HealingWinds>() is { } winds)
        {
            await winds.UseOne(choiceContext);
            var heal = ValkyrStrikeAmount(owner);
            foreach (var player in combatState.GetTeammatesOf(owner).Where(c => c.IsPlayer && c.IsAlive).ToList())
            {
                await CreatureCmd.Heal(player, heal);
            }
            return;
        }

        await ValkyrsDamage(choiceContext, owner, combatState.HittableEnemies, ValkyrStrikeDamage);
    }

    /// <summary>One Valkyr Block: the Valkyrs grant you 5 (+ Recon) Block (All Your Powers Combined: every player).</summary>
    public static Task ValkyrBlock(Creature owner) => ValkyrsBlock(owner, owner, ValkyrBlockAmount);

    // ── The Valkyrs ─────────────────────────────────────────────────────────

    /// <summary>
    /// True while the Valkyrs are dealing damage (used by effects that care about Valkyr damage).
    /// </summary>
    public static bool IsValkyrDamage { get; private set; }

    /// <summary>
    /// The Valkyrs deal damage: it is not affected by any of your modifiers (no dealer, no card source) except
    /// Recon, which adds to it. The target's own modifiers (like Vulnerable) still apply.
    /// </summary>
    public static async Task ValkyrsDamage(PlayerChoiceContext choiceContext, Creature owner, IEnumerable<Creature> targets, decimal amount)
    {
        amount += GetRecon(owner);
        var targetList = targets.Where(t => t.IsAlive).ToList();
        if (amount <= 0 || targetList.Count == 0) return;

        var previous = IsValkyrDamage;
        IsValkyrDamage = true;
        try
        {
            await CreatureCmd.Damage(choiceContext, targetList, amount, ValueProp.Move, null, null, null);
        }
        finally
        {
            IsValkyrDamage = previous;
        }
    }

    /// <summary>
    /// The Valkyrs grant Block: not affected by any of your modifiers (except Recon).
    /// </summary>
    public static async Task ValkyrsBlock(Creature owner, Creature target, decimal amount)
    {
        amount += GetRecon(owner);
        if (amount <= 0) return;
        await CreatureCmd.GainBlock(target, amount, ValueProp.Unpowered, null);

        // All Your Powers Combined: when you gain Block from your Valkyr Block Requests, ALL other players gain it too
        if (target != owner || owner.GetPower<FryAllYourPowersCombinedPower>() is not { } combined || owner.CombatState is null) return;
        combined.Trigger();
        foreach (var ally in owner.CombatState.GetTeammatesOf(owner).Where(c => c.IsPlayer && c.IsAlive && c != owner).ToList())
        {
            await CreatureCmd.GainBlock(ally, amount, ValueProp.Unpowered, null);
        }
    }

    /// <summary>Recon: added to each instance of damage and Block the Valkyrs deal or grant for this player.</summary>
    public static int GetRecon(Creature owner) => owner.GetPowerAmount<Recon>();

    public static async Task LoseAllRecon(Creature creature)
    {
        if (creature.GetPower<Recon>() is { } recon) await PowerCmd.Remove(recon);
    }

    public static async Task GainRecon(PlayerChoiceContext choiceContext, Creature creature, decimal amount, CardModel? source)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<Recon>(choiceContext, creature, amount, creature, source);
    }

    // ── Misc ────────────────────────────────────────────────────────────────

    /// <summary>Cool Down X: reduce the Star cost of ALL cards in your Hand by X until played.</summary>
    public static Task CoolDown(Player player, int x) => SpellMechanic.CoolDown(player, x);

    /// <summary>The player has played an Attack this turn.</summary>
    public static bool PlayedAttackThisTurn(Player player) => player.Creature.CombatState is { } combatState
        && CombatManager.Instance.History.CardPlaysFinished
            .Any(e => e.CardPlay.Card.Owner == player && e.CardPlay.Card.Type == CardType.Attack && e.HappenedThisTurn(combatState));

    public static bool IntendsToAttack(Creature? enemy)
    {
        return enemy?.Monster?.IntendsToAttack ?? false;
    }
}
