using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Quest card added by the Seek rest site option. Since 2026-11-29 it holds every Emerald picked on the Seek wheel
/// (<see cref="EmeraldMask"/>), not just the owner's character's.
/// At the start of every Elite fight, its combat copy is Exhausted and the team gets the challenges of all of them.
/// The first time the team wins one, the owner gains those Chaos Emeralds. If they had all seven Emeralds unlocked when
/// they Sought, a <see cref="Unity"/> is also added to the fight's rewards (it unlocks Act 4).
/// Every later Elite fight of the run keeps its challenges: since 2026-12-14 the card is removed from the Deck and they're
/// remembered on the player (<see cref="ChaosEmeraldHelper.WonChallenges"/>). Before that the card itself stayed in the Deck
/// (<see cref="EmeraldsWon"/>).
/// </summary>
[Pool(typeof(QuestCardPool))]
public class SpecialStage() : ShionTheBruiserCard(-1,
    CardType.Quest, CardRarity.Quest,
    TargetType.Self)
{
    public override int MaxUpgradeLevel => 0;
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];

    private bool _grantsCombo;

    /// <summary>
    /// Whether the owner had all seven Emeralds unlocked when they Sought (synced from the owner's save file): winning
    /// then also offers a <see cref="Unity"/>. The saved name predates the Telephone (it used to grant the
    /// combo "Chaos Emeralds" relic) and is kept so runs in progress still load it.
    /// </summary>
    [SavedProperty]
    public bool GrantsCombo
    {
        get => _grantsCombo;
        set
        {
            AssertMutable();
            _grantsCombo = value;
        }
    }

    private int _emeraldMask;

    /// <summary>
    /// Emeralds picked on the Seek wheel (bit = <see cref="ChaosEmeraldColor"/> value). 0 = a card from before the
    /// rework: the owner's character's Emerald.
    /// </summary>
    [SavedProperty]
    public int EmeraldMask
    {
        get => _emeraldMask;
        set
        {
            AssertMutable();
            _emeraldMask = value;
        }
    }

    private bool _emeraldsWon;

    /// <summary>
    /// Only set on cards from runs saved before 2026-12-14: the emeralds were already gained. Such a card still applies its
    /// challenges, and leaves the Deck like the others after the next Elite fight.
    /// </summary>
    [SavedProperty]
    public bool EmeraldsWon
    {
        get => _emeraldsWon;
        set
        {
            AssertMutable();
            _emeraldsWon = value;
        }
    }

    public static int MaskOf(IEnumerable<ChaosEmeraldColor> colors) => colors.Aggregate(0, (m, c) => m | (1 << (int)c));

    public static IReadOnlyList<ChaosEmeraldColor> ColorsOf(int mask) =>
        ChaosEmeraldHelper.AllColors.Where(c => (mask & (1 << (int)c)) != 0).ToList();

    // Set when the quest triggers at the start of an Elite fight; not saved (a reload restarts the fight).
    private bool _triggered;

    private Player? OwnerOrNull => IsMutable ? Owner : null;

    /// <summary>The Emeralds of this quest (empty for the canonical card).</summary>
    public IReadOnlyList<ChaosEmeraldColor> EmeraldColors => OwnerOrNull is not { } owner ? []
        : EmeraldMask == 0 ? [ChaosEmeraldHelper.ColorFor(owner)]
        : ColorsOf(EmeraldMask);

    private bool IsInDeck => Pile?.Type == PileType.Deck;

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            var colors = EmeraldColors;
            if (colors.Count == 0) return [];
            var tips = colors.SelectMany(ChallengeHoverTips)
                .Concat(colors.SelectMany(c => HoverTipFactory.FromRelic(ChaosEmeraldHelper.SoloRelic(c))));
            return GrantsCombo && !EmeraldsWon ? tips.Concat(HoverTipFactory.FromRelic(ModelDb.Relic<Unity>())) : tips;
        }
    }

    internal static IEnumerable<IHoverTip> ChallengeHoverTips(ChaosEmeraldColor color) => color switch
    {
        ChaosEmeraldColor.Purple => [HoverTipFactory.FromPower<PurpleEmeraldChallenge>()],
        ChaosEmeraldColor.Cyan => [HoverTipFactory.FromPower<CyanEmeraldChallenge>()],
        ChaosEmeraldColor.Green => [HoverTipFactory.FromPower<GreenEmeraldChallenge>()],
        ChaosEmeraldColor.Yellow => [HoverTipFactory.FromPower<YellowEmeraldChallenge>()],
        ChaosEmeraldColor.Blue => [HoverTipFactory.FromPower<BlueEmeraldChallenge>()],
        ChaosEmeraldColor.Red => [HoverTipFactory.FromPower<RitualPower>()],
        _ => [HoverTipFactory.FromPower<GreyEmeraldChallenge>()],
    };

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        var colors = EmeraldColors;
        string Challenge(string key) => new LocString("cards", $"SHIONTHEBRUISER-SPECIAL_STAGE.challenge_{key}").GetFormattedText();
        // One challenge on the same line, several as a list
        description.Add("Challenge", colors.Count switch
        {
            0 => " " + Challenge("any"),
            1 => " " + Challenge(ChaosEmeraldHelper.ColorKey(colors[0])),
            _ => string.Concat(colors.Select(c => "\n- " + Challenge(ChaosEmeraldHelper.ColorKey(c)))),
        });
        var names = colors.Count == 0
            ? [new LocString("cards", "SHIONTHEBRUISER-SPECIAL_STAGE.emerald_any").GetFormattedText()]
            : colors.Select(c => ChaosEmeraldHelper.SoloRelic(c).Title.GetFormattedText()).ToList();
        description.Add("Emerald", string.Join(", ", names.Select(n => $"[gold]{n}[/gold]")));
        description.Add("Telephone", IsMutable && GrantsCombo ? 1 : 0);
        description.Add("Won", EmeraldsWon ? 1 : 0);
    }

    public override async Task BeforeCombatStart()
    {
        _triggered = false;
        var colors = EmeraldColors;
        if (!IsInDeck || colors.Count == 0) return;
        var combatState = Owner.Creature.CombatState;
        if (combatState?.Encounter?.RoomType != RoomType.Elite) return;

        _triggered = true;
        var choiceContext = new BlockingPlayerChoiceContext();

        // The quest must leave the draw pile: exhaust this fight's copy of the card
        foreach (var copy in Owner.PlayerCombatState?.AllCards.Where(c => c.DeckVersion == this).ToList() ?? [])
        {
            await CardCmd.Exhaust(choiceContext, copy);
        }

        foreach (var color in colors)
        {
            await ChaosEmeraldHelper.ApplyChallenge(color, combatState, Owner, choiceContext);
        }
    }

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        var colors = EmeraldColors;
        if (!_triggered || !IsInDeck || colors.Count == 0) return;
        _triggered = false;
        var owner = Owner;
        // The challenges stay for the rest of the run, without the card
        foreach (var color in colors) ChaosEmeraldHelper.AddWonChallenge(owner, color);
        if (!EmeraldsWon) await GainRewards(room, owner, colors);
        await CardPileCmd.RemoveFromDeck(this);
    }

    private async Task GainRewards(CombatRoom room, Player owner, IReadOnlyList<ChaosEmeraldColor> colors)
    {
        // Several Special Stages can be in the deck at once (e.g. duplicated): their challenges all stacked,
        // but the owner only ever gets each Emerald once and one Unity.
        var grantsTelephone = GrantsCombo || owner.Deck.Cards
            .OfType<SpecialStage>()
            .Any(s => s != this && s._triggered && !s.EmeraldsWon && s.GrantsCombo);

        // Added to this fight's rewards (saved with the room, so a reload still offers it)
        var telephoneOffered = room.ExtraRewards.TryGetValue(owner, out var extras)
                               && extras.Any(r => r is RelicReward { Relic: Unity });
        if (grantsTelephone && !telephoneOffered && !owner.Relics.Any(r => r is Unity))
        {
            room.AddExtraReward(owner, new RelicReward(ModelDb.Relic<Unity>().ToMutable(), owner));
        }

        foreach (var color in colors)
        {
            if (ChaosEmeraldHelper.HeldColors(owner).Contains(color)) continue;
            await RelicCmd.Obtain(ChaosEmeraldHelper.SoloRelic(color).ToMutable(), owner);
        }
    }
}
