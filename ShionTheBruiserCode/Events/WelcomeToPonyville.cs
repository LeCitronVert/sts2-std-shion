using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Timeline;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Welcome to Ponyville. Any act. Appears once Slal's Ascension 2 is unlocked by anyone in the run
/// (= "Creative Soul" revealed: win a run in Ascension 1 with Slal), then for any character.
/// Every player needs 3+ upgraded cards in their Deck.
///
/// Four rounds of the song. Each round offers:
/// - Keep listening: downgrade 1 random card, go to the next round (the other two options get stronger).
///   On the 4th round it becomes "Wait for it": add Pony Form to your Deck, gain 5 Max HP.
/// - Run away: remove N cards from your Deck, add a curse (Regret, Doubt, Clumsy, Guilty).
/// - Drop on the floor: heal 10 x N HP, add N basic Defends (your character's) to your Deck.
/// N is the round number (1 to 4).
/// </summary>
public sealed class WelcomeToPonyville : DreamersEventModel
{
    private const int Rounds = 4;
    private const string RemovedKey = "Removed";
    private const string DefendsKey = "Defends";
    private const string CurseNameKey = "CurseName";

    private static IReadOnlyList<CardModel> RunAwayCurses =>
    [
        ModelDb.Card<Regret>(),
        ModelDb.Card<Doubt>(),
        ModelDb.Card<Clumsy>(),
        ModelDb.Card<Guilty>(),
    ];

    /// <summary>0 to 3: how many times you kept listening.</summary>
    private int _round;

    private int Round
    {
        get => _round;
        set
        {
            AssertMutable();
            _round = value;
        }
    }

    private int N => Round + 1;
    private bool IsLastRound => Round >= Rounds - 1;
    private CardModel RunAwayCurse => RunAwayCurses[Math.Min(Round, RunAwayCurses.Count - 1)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(RemovedKey, 1),
        new HealVar(10),
        new DynamicVar(DefendsKey, 1),
        new MaxHpVar(5),
        new StringVar(CurseNameKey),
    ];

    public override bool IsAllowed(IRunState runState) =>
        runState.UnlockState.IsEpochRevealed<SlalCreativeSoulEpoch>()
        && runState.Players.All(p => p.Deck.Cards.Count(c => c.IsUpgraded) >= 3);

    public override void CalculateVars()
    {
        DynamicVars[RemovedKey].BaseValue = N;
        DynamicVars.Heal.BaseValue = 10 * N;
        DynamicVars[DefendsKey].BaseValue = N;
        ((StringVar)DynamicVars[CurseNameKey]).StringValue = RunAwayCurse.Title;
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => Options();

    private IReadOnlyList<EventOption> Options()
    {
        var defend = BasicDefend(Owner);
        IHoverTip[] defendTips = defend == null ? [] : [HoverTipFactory.FromCard(defend)];
        return
        [
            IsLastRound
                ? new EventOption(this, WaitForIt, $"{Id.Entry}.pages.ALL.options.WAIT_FOR_IT", HoverTipFactory.FromCardWithCardHoverTips<SlalPonyForm>())
                : new EventOption(this, KeepListening, $"{Id.Entry}.pages.ALL.options.KEEP_LISTENING"),
            new EventOption(this, RunAway, $"{Id.Entry}.pages.ALL.options.RUN_AWAY", HoverTipFactory.FromCard(RunAwayCurse)),
            new EventOption(this, DropOnTheFloor, $"{Id.Entry}.pages.ALL.options.DROP_ON_THE_FLOOR", defendTips),
        ];
    }

    private async Task KeepListening()
    {
        var player = Owner!;
        var upgraded = PileType.Deck.GetPile(player).Cards.Where(c => c.IsUpgraded).ToList();
        if (upgraded.Count > 0)
        {
            var card = Rng.NextItem(upgraded)!;
            CardCmd.Downgrade(card);
            CardCmd.Preview(card, 2f, CardPreviewStyle.EventLayout);
        }

        Round++;
        CalculateVars();
        SetEventState(L10NLookup($"{Id.Entry}.pages.KEEP_LISTENING_{Round}.description"), Options());
    }

    private async Task WaitForIt()
    {
        var player = Owner!;
        var card = player.RunState.CreateCard(ModelDb.Card<SlalPonyForm>(), player);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
        await CreatureCmd.GainMaxHp(player.Creature, DynamicVars.MaxHp.BaseValue);
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.WAIT_FOR_IT.description"));
    }

    private async Task RunAway()
    {
        var player = Owner!;
        var removed = (await CardSelectCmd.FromDeckForRemoval(player, new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, N))).ToList();
        if (removed.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(removed);
        }
        var curse = player.RunState.CreateCard(RunAwayCurse, player);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(curse, PileType.Deck), 2f);

        // Rounds 1-2 share their text, then each round has its own
        var page = Round switch
        {
            <= 1 => "RUN_AWAY",
            2 => "RUN_AWAY_DIZZY",
            _ => "RUN_AWAY_RUDE",
        };
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.{page}.description"));
    }

    private async Task DropOnTheFloor()
    {
        var player = Owner!;
        await CreatureCmd.Heal(player.Creature, DynamicVars.Heal.BaseValue);

        if (BasicDefend(player) is { } defend)
        {
            var results = new List<CardPileAddResult>();
            for (var i = 0; i < N; i++)
            {
                results.Add(await CardPileCmd.Add(player.RunState.CreateCard(defend, player), PileType.Deck));
            }
            CardCmd.PreviewCardPileAdd(results, 2f);
        }

        SetEventFinished(L10NLookup($"{Id.Entry}.pages.{(IsLastRound ? "DROP_DODGE" : "DROP_FAINT")}.description"));
    }

    /// <summary>
    /// The player's character's basic Defend (from its starting Deck, else its card pool). Null if it has none.
    /// </summary>
    private static CardModel? BasicDefend(Player? player)
    {
        if (player == null) return null;
        static bool IsBasicDefend(CardModel c) => c.Rarity == CardRarity.Basic && c.Tags.Contains(CardTag.Defend);
        return player.Character.StartingDeck.FirstOrDefault(IsBasicDefend)
               ?? player.Character.CardPool.AllCards.FirstOrDefault(IsBasicDefend);
    }
}
