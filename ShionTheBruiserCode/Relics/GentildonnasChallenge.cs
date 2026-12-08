using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

public enum GentildonnaChallengeKind
{
    Power,
    Guts,
    Wit,
}

/// <summary>
/// Gentildonna's Challenge, from Tracen Rivalry (Events/TracenRivalry.cs). Shown in the relic bar (hidden until 2026-12-08). It
/// tracks the player's challenge for the next Boss fight, shown by the indicator above the energy counter
/// (Visuals/GentildonnaIndicator.cs: red while unfulfilled, green once fulfilled).
/// Singleplayer / multiplayer goals:
/// - Power: deal at least 20% of the boss' HP in one card / personally deal at least 60% of the boss' HP in the fight.
/// - Guts: don't take more than 33% of your Max HP in unblocked damage (since 2026-12-08; was: take 200% of your Max HP,
///   Blocked included) / lose more HP than any teammate.
/// - Wit: gain buffs and apply debuffs, at least 10/15/20 (Act 1/2/3) / more than any teammate.
/// "The boss' HP" = the highest Max HP among the enemies when the fight starts. Buffs and debuffs count their amounts
/// (stacks), from any source: buffs the player gains, debuffs the player applies to enemies.
/// Fulfilled when the boss fight is won: Generous Rewards (a Rare card reward, 150 Gold, a random Rare potion, a random
/// relic) join that fight's rewards. Win or not, the relic goes away after that fight.
/// Progress lives in the relic for the fight only (a fight restarts from scratch when reloaded).
/// </summary>
[Pool(typeof(EventRelicPool))]
public class GentildonnasChallenge : ShionTheBruiserRelic
{
    public const decimal PowerSoloPercent = 20m;
    public const decimal PowerMultiPercent = 60m;
    /// <summary>Solo Guts: the most unblocked damage allowed, in % of Max HP.</summary>
    public const decimal GutsSoloPercent = 33m;
    public static readonly int[] WitSoloGoal = [10, 15, 20];
    public const int GenerousGold = 150;

    public override RelicRarity Rarity => RelicRarity.Event;

    public override bool IsAllowedInShops => false;

    public override bool ShouldFlashOnPlayer => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(GenerousGold)];

    private int _kind;

    [SavedProperty]
    public int Kind
    {
        get => _kind;
        set
        {
            AssertMutable();
            _kind = value;
        }
    }

    public GentildonnaChallengeKind Challenge => (GentildonnaChallengeKind)Kind;

    // ── Fight tracking (every player's numbers, for the multiplayer comparisons) ──────────────────────────────────

    private bool _active;
    private decimal _bossHp;
    private CardModel? _currentCard;
    private decimal _currentCardDamage;
    private decimal _bestCardDamage;
    private readonly Dictionary<Player, decimal> _damageDealt = [];
    private readonly Dictionary<Player, decimal> _hpLost = [];
    private readonly Dictionary<Player, decimal> _buffsAndDebuffs = [];

    /// <summary>In a Boss fight, tracking.</summary>
    public bool IsActive => _active;

    private static bool IsBossFight(ICombatState? combatState) => combatState?.Encounter?.RoomType == RoomType.Boss;

    private bool IsMultiplayer => Owner.RunState.Players.Count > 1;

    public override Task BeforeCombatStart()
    {
        _active = IsBossFight(Owner.Creature.CombatState);
        _bossHp = 0m;
        _currentCard = null;
        _currentCardDamage = 0m;
        _bestCardDamage = 0m;
        _damageDealt.Clear();
        _hpLost.Clear();
        _buffsAndDebuffs.Clear();
        if (_active && Owner.Creature.CombatState is { } combatState)
        {
            _bossHp = combatState.Enemies.Select(e => (decimal)e.MaxHp).DefaultIfEmpty(0m).Max();
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (_active && cardPlay.Card.Owner == Owner)
        {
            _currentCard = cardPlay.Card;
            _currentCardDamage = 0m;
        }
        return Task.CompletedTask;
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (!_active || dealer?.Player is not { } player || !target.IsEnemy) return Task.CompletedTask;
        var dealt = (decimal)(result.UnblockedDamage + result.BlockedDamage);
        Add(_damageDealt, player, dealt);

        if (player == Owner && cardSource != null && cardSource == _currentCard)
        {
            _currentCardDamage += dealt;
            _bestCardDamage = Math.Max(_bestCardDamage, _currentCardDamage);
        }
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!_active || target.Player is not { } player || target.IsPet) return Task.CompletedTask;
        Add(_hpLost, player, result.UnblockedDamage);
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!_active || amount <= 0m || !power.IsVisible) return Task.CompletedTask;
        // A buff the player gains
        if (power.Type == PowerType.Buff && power.Owner.Player is { } gainer && !power.Owner.IsPet)
        {
            Add(_buffsAndDebuffs, gainer, amount);
        }
        // A debuff the player applies to an enemy
        else if (power.Type == PowerType.Debuff && power.Owner.IsEnemy && applier?.Player is { } applierPlayer)
        {
            Add(_buffsAndDebuffs, applierPlayer, amount);
        }
        return Task.CompletedTask;
    }

    private static void Add(Dictionary<Player, decimal> table, Player player, decimal amount)
    {
        if (amount <= 0m) return;
        table[player] = table.GetValueOrDefault(player) + amount;
    }

    // ── Progress ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Where the challenge stands. Goal-based: Value / Goal. Comparison (multiplayer Guts and Wit): Value against
    /// BestTeammate, fulfilled when strictly more.
    /// </summary>
    public readonly record struct Progress(decimal Value, decimal Goal, decimal BestTeammate, bool IsComparison, bool Fulfilled);

    public Progress CurrentProgress
    {
        get
        {
            var multiplayer = IsMultiplayer;
            switch (Challenge)
            {
                case GentildonnaChallengeKind.Power:
                {
                    var percent = multiplayer ? PowerMultiPercent : PowerSoloPercent;
                    var goal = Math.Ceiling(_bossHp * percent / 100m);
                    var value = multiplayer ? _damageDealt.GetValueOrDefault(Owner) : _bestCardDamage;
                    return new Progress(value, goal, 0m, false, goal > 0m && value >= goal);
                }
                case GentildonnaChallengeKind.Guts when !multiplayer:
                {
                    // A limit, not a goal: fulfilled as long as the unblocked damage stays at or under it
                    var limit = Math.Floor(Owner.Creature.MaxHp * GutsSoloPercent / 100m);
                    var value = _hpLost.GetValueOrDefault(Owner);
                    return new Progress(value, limit, 0m, false, value <= limit);
                }
                case GentildonnaChallengeKind.Guts:
                    return Compare(_hpLost);
                case GentildonnaChallengeKind.Wit when !multiplayer:
                {
                    decimal goal = WitGoal(Owner.RunState);
                    var value = _buffsAndDebuffs.GetValueOrDefault(Owner);
                    return new Progress(value, goal, 0m, false, value >= goal);
                }
                default:
                    return Compare(_buffsAndDebuffs);
            }
        }
    }

    private Progress Compare(Dictionary<Player, decimal> table)
    {
        var value = table.GetValueOrDefault(Owner);
        var best = Owner.RunState.Players.Where(p => p != Owner).Select(p => table.GetValueOrDefault(p)).DefaultIfEmpty(0m).Max();
        return new Progress(value, 0m, best, true, value > best);
    }

    public static int WitGoal(IRunState runState) => WitSoloGoal[Math.Clamp(runState.CurrentActIndex, 0, WitSoloGoal.Length - 1)];

    /// <summary>The indicator's hover text: the challenge, where it stands, the reward.</summary>
    public string IndicatorDescription()
    {
        var progress = CurrentProgress;
        var multiplayer = IsMultiplayer;

        var challenge = new LocString("relics", $"{Id.Entry}.challenges.{Challenge.ToString().ToUpperInvariant()}{(multiplayer ? "_MP" : "")}");
        challenge.Add(new DynamicVar("Goal", progress.Goal));
        challenge.Add(new DynamicVar("Percent", Challenge switch
        {
            GentildonnaChallengeKind.Power => multiplayer ? PowerMultiPercent : PowerSoloPercent,
            GentildonnaChallengeKind.Guts => GutsSoloPercent,
            _ => 0m,
        }));

        // The color tag is opened and closed here so the pair always matches (red/green close with [/red]/[/green])
        var color = progress.Fulfilled ? "green" : "red";
        var status = new LocString("relics", $"{Id.Entry}.{(progress.IsComparison ? "progressMp" : "progress")}");
        status.Add(new StringVar("Value", $"[{color}]{progress.Value:0}[/{color}]"));
        status.Add(new DynamicVar("Goal", progress.Goal));
        status.Add(new DynamicVar("Best", progress.BestTeammate));

        var reward = new LocString("relics", $"{Id.Entry}.reward");
        reward.Add(new DynamicVar("Gold", GenerousGold));

        return $"{challenge.GetFormattedText()}\n\n{status.GetFormattedText()}\n\n{reward.GetFormattedText()}";
    }

    // ── End of the boss fight ──────────────────────────────────────────────────────────────────────────────────

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        if (!_active) return;
        _active = false;

        if (CurrentProgress.Fulfilled)
        {
            foreach (var reward in GenerousRewards()) room.AddExtraReward(Owner, reward);
        }
        await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(this);
    }

    private IEnumerable<Reward> GenerousRewards()
    {
        var player = Owner;
        var rareCards = new CardCreationOptions(
                [player.Character.CardPool], CardCreationSource.Other, CardRarityOddsType.Uniform,
                c => c.Rarity == CardRarity.Rare)
            .WithFlags(CardCreationFlags.NoRarityModification | CardCreationFlags.NoCardPoolModifications);
        yield return new CardReward(rareCards, 3, player);
        yield return new GoldReward(GenerousGold, player);

        var rarePotions = PotionFactory.GetPotionOptions(player).Where(p => p.Rarity == PotionRarity.Rare).OrderBy(p => p.Id).ToList();
        if (rarePotions.Count > 0)
        {
            yield return new PotionReward(player.PlayerRng.Rewards.NextItem(rarePotions)!.ToMutable(), player);
        }
        yield return new RelicReward(player);
    }
}
