using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Patches;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>The Emerald wheel's section icons (images/ui/emerald_wheel), reused as the Emerald powers' icons.</summary>
internal static class EmeraldPowerIcons
{
    public static string Path(string name) =>
        System.IO.Path.Join(MainFile.ResPath, "images", "ui", "emerald_wheel", name + "_available.png");
}

// ═════════════════════════════════════════════════════════════════════════════
//  Passives: each held Chaos Emerald applies its passive at the start of every fight (ChaosEmeraldRelic).
//  Playing that emerald's Emerald Power (its Burst) turns the passive off from the start of your next turn.
//  Since 2026-11-30 they cost no Rings any more: a passive always applies, until its Burst is played that fight.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>
/// A Chaos Emerald's passive (applied by <see cref="Relics.ChaosEmeraldRelic"/> at the start of each fight). Playing its
/// Emerald Power (<see cref="EmeraldPowerCard"/>) calls <see cref="TurnOffNextTurn"/>: it stays on for the rest of this
/// turn, then is removed at the start of the owner's next turn.
/// </summary>
public abstract class EmeraldPassive : ShionTheBruiserPower
{
    public const string EndingKey = "Ending";

    public override PowerType Type => PowerType.Buff;

    // Never stacks (Apply skips it if already there)
    public override PowerStackType StackType => PowerStackType.Single;

    public abstract ChaosEmeraldColor Color { get; }
    protected abstract string IconName { get; }

    // Same icon as its Emerald wheel section
    public override string CustomPackedIconPath => EmeraldPowerIcons.Path(IconName);
    public override string CustomBigIconPath => EmeraldPowerIcons.Path(IconName);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EndingKey, 0)];

    /// <summary>Whether it's giving its owner that buff right now. Helplessness doesn't cancel it.</summary>
    public virtual bool IsGiving(PowerModel buff) => false;

    public bool Ending => DynamicVars[EndingKey].BaseValue > 0;

    public void TurnOffNextTurn()
    {
        AssertMutable();
        DynamicVars[EndingKey].BaseValue = 1;
        Flash();
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (Ending && participants.Contains(Owner)) await PowerCmd.Remove(this);
    }

    public static EmeraldPassive? Get(Creature creature, ChaosEmeraldColor color) =>
        creature.Powers.OfType<EmeraldPassive>().FirstOrDefault(p => p.Color == color);

    /// <summary>Applies that color's passive (once: it doesn't stack).</summary>
    public static async Task Apply(PlayerChoiceContext choiceContext, Creature creature, ChaosEmeraldColor color)
    {
        if (Get(creature, color) is not null) return;
        switch (color)
        {
            case ChaosEmeraldColor.Cyan: await PowerCmd.Apply<EmeraldWater>(choiceContext, creature, 1m, creature, null); break;
            case ChaosEmeraldColor.Purple: await PowerCmd.Apply<EmeraldVision>(choiceContext, creature, 1m, creature, null); break;
            case ChaosEmeraldColor.Green: await PowerCmd.Apply<EmeraldIvy>(choiceContext, creature, 1m, creature, null); break;
            case ChaosEmeraldColor.Yellow: await PowerCmd.Apply<EmeraldSlow>(choiceContext, creature, 1m, creature, null); break;
            case ChaosEmeraldColor.Blue: await PowerCmd.Apply<EmeraldAvatar>(choiceContext, creature, 1m, creature, null); break;
            case ChaosEmeraldColor.Red: await PowerCmd.Apply<EmeraldBullet>(choiceContext, creature, 1m, creature, null); break;
            default: await PowerCmd.Apply<EmeraldExtra>(choiceContext, creature, 1m, creature, null); break;
        }
    }

    /// <summary>The Emerald Power cards themselves never trigger "first card / Power you play" passives.</summary>
    protected static bool IsEmeraldPower(CardModel card) => card is EmeraldPowerCard;
}

/// <summary>
/// Water passive (Cyan): the first Power you play from your Hand each turn adds an Ethereal copy of itself to your Hand
/// (Emerald Powers are skipped and don't use it up).
/// </summary>
public sealed class EmeraldWater : EmeraldPassive
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Cyan;
    protected override string IconName => "water";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

    private bool _usedThisTurn;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (_usedThisTurn || !cardPlay.IsFirstInSeries || card.Owner.Creature != Owner || card.Type != CardType.Power ||
            IsEmeraldPower(card) || cardPlay.IsAutoPlay || CardAutoPlayTracker.IsBeingAutoPlayed(card)) return;
        if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.CombatState is not { } combatState) return;
        _usedThisTurn = true;
        Flash();
        var copy = combatState.CloneCard(card);
        if (!copy.Keywords.Contains(CardKeyword.Ethereal)) copy.AddKeyword(CardKeyword.Ethereal);
        Interesting.Mark(copy);
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, card.Owner);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner)) _usedThisTurn = false;
        return Task.CompletedTask;
    }
}

/// <summary>
/// Vision passive (Purple): Attack damage you take from enemies is reduced by 3 (before Vulnerable etc.).
/// </summary>
public sealed class EmeraldVision : EmeraldPassive
{
    public const decimal Reduction = 3m;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Purple;
    protected override string IconName => "vision";

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
        , CardPlay? cardPlay
    )
    {
        if (target != Owner || dealer == null || dealer.Side == Owner.Side || !props.IsPoweredAttack() || amount <= 0) return 0m;
        return -Math.Min(Reduction, amount);
    }
}

/// <summary>
/// Ivy passive (Green, since 2026-12-02): at the start of your turn (after the draw), if you have less than
/// <see cref="MaxVines"/> Vines in your Hand, add 1 (unupgraded) to your Hand.
/// </summary>
public sealed class EmeraldIvy : EmeraldPassive
{
    public const int MaxVines = 2;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Green;
    protected override string IconName => "ivy";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Vine>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Owner.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        if (Owner.CombatState is not { } combatState) return;
        if (PileType.Hand.GetPile(player).Cards.Count(c => c is Vine) >= MaxVines) return;
        Flash();
        var vine = combatState.CreateCard<Vine>(player);
        Interesting.Mark(vine);
        await CardPileCmd.AddGeneratedCardToCombat(vine, PileType.Hand, player);
    }
}

/// <summary>
/// Slow passive (Yellow, since 2026-11-30): your Attack damage to enemies without Block is increased by 2 (per hit; 1 before 2026-12-02). Pure
/// hook: it only reads the target's current Block.
/// </summary>
public sealed class EmeraldSlow : EmeraldPassive
{
    public const decimal Bonus = 2m;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Yellow;
    protected override string IconName => "slow";

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
        , CardPlay? cardPlay
    )
    {
        if (dealer != Owner || target == null || target.Side == Owner.Side || !props.IsPoweredAttack()) return 0m;
        return target.Block <= 0 ? Bonus : 0m;
    }
}

/// <summary>
/// Avatar passive (Blue, since 2026-12-02): gain 1 additional energy at the start of your turn (after the energy reset,
/// so it isn't wiped).
/// </summary>
public sealed class EmeraldAvatar : EmeraldPassive
{
    public const int Energy = 1;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Blue;
    protected override string IconName => "avatar";

    public override async Task AfterEnergyReset(Player player)
    {
        if (player.Creature != Owner || Owner.IsDead) return;
        Flash();
        await PlayerCmd.GainEnergy(Energy, player);
    }
}

/// <summary>
/// Bullet passive (Red, since 2026-12-17): the first time you hit a Vulnerable enemy each turn, gain 1 Strength and heal
/// 1 HP. Until 2026-12-17: whenever you attacked one, heal 1 HP and draw 1 card. Until 2026-12-08: they lost 1 Strength
/// this turn (<see cref="BulletStrengthDown"/>, now unused).
/// </summary>
public sealed class EmeraldBullet : EmeraldPassive
{
    public const int Heal = 1;
    public const int Strength = 1;

    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Red;
    protected override string IconName => "bullet";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    private bool _usedThisTurn;
    private bool _givingStrength;

    public override bool IsGiving(PowerModel buff) => _givingStrength && buff is StrengthPower;

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (_usedThisTurn || command.Attacker != Owner || Owner.IsDead) return;
        var hitVulnerable = command.Results.SelectMany(r => r).Select(r => r.Receiver)
            .Any(c => c.Side != Owner.Side && c.HasPower<VulnerablePower>());
        if (!hitVulnerable) return;
        _usedThisTurn = true;
        Flash();
        _givingStrength = true;
        try
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Strength, Owner, null);
        }
        finally
        {
            _givingStrength = false;
        }
        await CreatureCmd.Heal(Owner, Heal);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner)) _usedThisTurn = false;
        return Task.CompletedTask;
    }
}

/// <summary>
/// Extra passive (Grey, since 2026-12-24): at the end of your turn, a random Attack or Skill in your Discard Pile that you
/// played this turn is shown; you may shuffle a copy of it into your Draw Pile. The copy is never Interesting. Runs before the Hand is discarded, after the other end
/// of turn effects. Nothing is asked when no card qualifies. Until 2026-12-14: a random card there gained Replay 1.
/// </summary>
public sealed class EmeraldExtra : EmeraldPassive
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Grey;
    protected override string IconName => "extra";

    public override async Task BeforeFlushLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Owner.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        var playedThisTurn = CombatManager.Instance.History.CardPlaysStarted
            .Where(e => e.Actor == Owner && e.HappenedThisTurn(CombatState))
            .Select(e => e.CardPlay.Card)
            .ToHashSet();
        var discard = PileType.Discard.GetPile(player);
        var options = discard.Cards.Where(c => c.Type is CardType.Attack or CardType.Skill && playedThisTurn.Contains(c)).ToList();
        if (player.RunState.Rng.CombatCardSelection.NextItem(options) is not { } card) return;

        var copy = card.CreateClone();
        if (copy.Keywords.Contains(DreamersKeywords.Interesting)) copy.RemoveKeyword(DreamersKeywords.Interesting);
        var chosen = await CardSelectCmd.FromChooseACardScreen(choiceContext, [copy], player, canSkip: true);
        // On live, opening a choice takes back the "End Turn" and would unlock the Hand until it's discarded
        if (LocalContext.IsMe(player)) CombatManager.Instance.OnEndedTurnLocally();
        if (chosen == null || Owner.IsDead || CombatManager.Instance.IsOverOrEnding) return;

        Flash();
        CardCmd.PreviewCardPileAdd(
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Draw, player, CardPilePosition.Random));
    }
}

// ═════════════════════════════════════════════════════════════════════════════
//  Bursts with a lasting part (applied by the Emerald Power cards). Same icon as their emerald.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>A temporary Burst effect, removed at the end of its owner's turn (or after Amount turns for counters).</summary>
public abstract class EmeraldBurst : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected abstract string IconName { get; }

    public override string CustomPackedIconPath => EmeraldPowerIcons.Path(IconName);
    public override string CustomBigIconPath => EmeraldPowerIcons.Path(IconName);

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}

/// <summary>
/// Ivy Burst (since 2026-12-02): this turn, whenever you play a card, draw Amount (1, upgraded 2) cards. The Ivy card
/// that applied it doesn't trigger it; Replays don't either (one draw per card played).
/// </summary>
public sealed class EmeraldIvyBurst : EmeraldBurst
{
    protected override string IconName => "ivy";

    private CardModel? _source;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _source = cardSource;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (card == _source || card.Owner.Creature != Owner || !cardPlay.IsFirstInSeries) return;
        if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.Player is not { } player) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}

/// <summary>
/// Slow Burst (since 2026-11-30): <see cref="EmeraldPowerSlow"/> gives every enemy Slow for this turn plus a bonus to it.
/// This power only remembers the Slow it added to enemies that didn't have any, and removes it at the end of your turn
/// (enemies that already had Slow keep theirs; the bonus goes away when their own Slow resets at their turn start).
/// </summary>
public sealed class EmeraldSlowBurst : EmeraldBurst
{
    protected override string IconName => "slow";

    private readonly List<SlowPower> _added = [];

    // Protected on PowerModel: can't be called on another power from here
    private static readonly Action<PowerModel> RefreshDisplay =
        AccessTools.MethodDelegate<Action<PowerModel>>(AccessTools.Method(typeof(PowerModel), "InvokeDisplayAmountChanged"));

    private static readonly Action<PowerModel> FlashPower =
        AccessTools.MethodDelegate<Action<PowerModel>>(AccessTools.Method(typeof(PowerModel), "Flash"));

    /// <summary>Gives the enemy Slow if needed and adds <paramref name="bonus"/> cards' worth (10% each) to it.</summary>
    public async Task SlowDown(PlayerChoiceContext choiceContext, Creature enemy, int bonus, CardModel? cardSource)
    {
        AssertMutable();
        var hadSlow = enemy.HasPower<SlowPower>();
        if (!hadSlow) await PowerCmd.Apply<SlowPower>(choiceContext, enemy, 1m, Owner, cardSource);
        // Artifact can stop it
        if (enemy.GetPower<SlowPower>() is not { } slow) return;
        if (!hadSlow) _added.Add(slow);
        slow.DynamicVars["SlowAmount"].BaseValue += bonus;
        slow.DynamicVars["DisplayAmount"].BaseValue = slow.DynamicVars["SlowAmount"].BaseValue * 10m;
        RefreshDisplay(slow);
        FlashPower(slow);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        foreach (var slow in _added.ToList())
        {
            if (slow.Owner is { IsAlive: true } && slow.Owner.Powers.Contains(slow)) await PowerCmd.Remove(slow);
        }
        _added.Clear();
        await PowerCmd.Remove(this);
    }
}

/// <summary>
/// Avatar Burst: the cards chosen with Avatar cost all your energy, like an X-cost card, and are played X more times
/// (X = energy spent), until they're played (not only this turn). An X-cost card stays X-cost and is also replayed X
/// times. The cost is set in a pure hook (reads the current energy); X is captured when the energy is actually spent.
/// Removed once none of its cards are waiting anymore.
/// </summary>
public sealed class EmeraldAvatarBurst : EmeraldBurst
{
    protected override string IconName => "avatar";

    private readonly List<CardModel> _chosen = [];
    private readonly Dictionary<CardModel, int> _x = [];

    /// <summary>Whether this card is one of the Avatar's chosen cards (read-only, for visuals and text).</summary>
    public bool IsChosen(CardModel card) => _chosen.Contains(card);

    /// <summary>Whether that card is currently an Avatar card in its owner's Hand (shows "X" and "Replay X").</summary>
    public static bool IsAvatarCardInHand(CardModel? card) =>
        card is { CombatState: not null } && card.Pile?.Type == PileType.Hand
        && card.Owner?.Creature?.GetPower<EmeraldAvatarBurst>() is { } burst && burst.IsChosen(card);

    public void Choose(CardModel card)
    {
        AssertMutable();
        if (!_chosen.Contains(card)) _chosen.Add(card);
        Interesting.Mark(card);
        card.InvokeEnergyCostChanged();
        Flash();
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (!_chosen.Contains(card) || originalCost < 0 || card.Pile?.Type != PileType.Hand) return false;
        modifiedCost = Owner.Player?.PlayerCombatState?.Energy ?? 0;
        return true;
    }

    // Real plays only (SpendResources): the card that uses it up
    public override Task AfterEnergySpent(CardModel card, int amount)
    {
        if (!_chosen.Contains(card)) return Task.CompletedTask;
        _x[card] = Math.Max(0, amount);
        Flash();
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        _x.TryGetValue(card, out var x) && x > 0 ? playCount + x : playCount;

    // Visuals: each Replay is done by a double of the player walking in (EmeraldBurstVfx)
    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.PlayIndex == 0 || !_chosen.Contains(cardPlay.Card)) return;
        await Visuals.EmeraldBurstVfx.EnterAvatarDouble(Owner, cardPlay.PlayIndex);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (!_chosen.Contains(card)) return;
        Visuals.EmeraldBurstVfx.EndAvatarReplay(Owner);
        // Kept until its last Replay (the play count is already set), so the doubles keep coming
        if (cardPlay.PlayIndex < cardPlay.PlayCount - 1 && !CombatManager.Instance.IsOverOrEnding) return;
        Visuals.EmeraldBurstVfx.LeaveAvatarDoubles(Owner);
        _chosen.Remove(card);
        _x.Remove(card);
        if (_chosen.Count == 0) await PowerCmd.Remove(this);
    }

    // Lasts until its cards are played, not just this turn
    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        Task.CompletedTask;
}
