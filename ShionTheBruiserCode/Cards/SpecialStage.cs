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
/// Quest card added by the Seek rest site option.
/// At the start of the next Elite fight, its combat copy is Exhausted and the team gets the owner's Emerald challenge.
/// If the team wins, the deck card is removed and the owner gains their Chaos Emerald. If they had all seven Emeralds
/// unlocked when they Sought, a <see cref="ChaosTelephone"/> is also added to the fight's rewards (it unlocks Act 4).
/// The deck card stays in the deck during that fight so that reloading the fight triggers it again.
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
    /// then also offers a <see cref="ChaosTelephone"/>. The saved name predates the Telephone (it used to grant the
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

    // Set when the quest triggers at the start of an Elite fight; not saved (a reload restarts the fight).
    private bool _triggered;

    private Player? OwnerOrNull => IsMutable ? Owner : null;

    private ChaosEmeraldColor? EmeraldColor => OwnerOrNull is { } owner ? ChaosEmeraldHelper.ColorFor(owner) : null;

    private bool IsInDeck => Pile?.Type == PileType.Deck;

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (EmeraldColor is not { } color) return [];
            var tips = ChallengeHoverTips(color).Concat(HoverTipFactory.FromRelic(ChaosEmeraldHelper.SoloRelic(color)));
            return GrantsCombo ? tips.Concat(HoverTipFactory.FromRelic(ModelDb.Relic<ChaosTelephone>())) : tips;
        }
    }

    private static IEnumerable<IHoverTip> ChallengeHoverTips(ChaosEmeraldColor color) => color switch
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
        var colorKey = EmeraldColor is { } color ? ChaosEmeraldHelper.ColorKey(color) : "any";
        description.Add("Challenge", new LocString("cards", $"SHIONTHEBRUISER-SPECIAL_STAGE.challenge_{colorKey}"));
        description.Add("Emerald", EmeraldColor is { } c
            ? ChaosEmeraldHelper.SoloRelic(c).Title
            : new LocString("cards", "SHIONTHEBRUISER-SPECIAL_STAGE.emerald_any"));
        description.Add("Telephone", IsMutable && GrantsCombo ? 1 : 0);
    }

    public override async Task BeforeCombatStart()
    {
        _triggered = false;
        if (!IsInDeck || EmeraldColor is not { } color) return;
        var combatState = Owner.Creature.CombatState;
        if (combatState?.Encounter?.RoomType != RoomType.Elite) return;

        _triggered = true;
        var choiceContext = new BlockingPlayerChoiceContext();

        // The quest must leave the draw pile: exhaust this fight's copy of the card
        foreach (var copy in Owner.PlayerCombatState?.AllCards.Where(c => c.DeckVersion == this).ToList() ?? [])
        {
            await CardCmd.Exhaust(choiceContext, copy);
        }

        await ChaosEmeraldHelper.ApplyChallenge(color, combatState, Owner, choiceContext);
    }

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        if (!_triggered || !IsInDeck || EmeraldColor is not { } color) return;
        _triggered = false;

        var owner = Owner;

        // Several Special Stages can be in the deck at once (e.g. duplicated): their challenges all stacked,
        // but the owner only ever gets one Emerald and one Chaos Telephone. The first quest to resolve grants them
        // (the Telephone if any of the triggered quests grants it); the others are simply removed.
        var grantsTelephone = GrantsCombo || owner.Deck.Cards
            .OfType<SpecialStage>()
            .Any(s => s != this && s._triggered && s.GrantsCombo);

        await CardPileCmd.RemoveFromDeck(this);

        // Added to this fight's rewards (saved with the room, so a reload still offers it)
        var telephoneOffered = room.ExtraRewards.TryGetValue(owner, out var extras)
                               && extras.Any(r => r is RelicReward { Relic: ChaosTelephone });
        if (grantsTelephone && !telephoneOffered && !owner.Relics.Any(r => r is ChaosTelephone))
        {
            room.AddExtraReward(owner, new RelicReward(ModelDb.Relic<ChaosTelephone>().ToMutable(), owner));
        }

        if (ChaosEmeraldHelper.HasOwnEmerald(owner)) return;
        await RelicCmd.Obtain(ChaosEmeraldHelper.SoloRelic(color).ToMutable(), owner);
    }
}
