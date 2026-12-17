using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Base class for Team-Up cards: multiplayer cards (Rare unless told otherwise) played by two players.
/// When the Initiator plays it, every Partner of the right class gets an Ethereal, Exhaust copy.
/// The effect happens when one Partner plays that copy (the other copies are Exhausted), and both players animate.
/// The copy shows the ".partnerDescription" text (TeamUpDescriptionPatch).
/// Team-Ups are never generated in combat or by modifiers, and loot only offers them with the Partner's class in the run (TeamUpLootPatch).
/// Each Initiator class has its own subclass (<see cref="ShionTeamUpCard"/>, <see cref="SeelsTeamUpCard"/>) that puts the card in its pool.
/// </summary>
public abstract class TeamUpCard(int cost, CardType type, TargetType target, CardRarity rarity = CardRarity.Rare) :
    CustomCardModel(cost, type, rarity, target)
{
    // ── Image paths ──────────────────────────────────────────────────────────
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath(PortraitPlaceholder);
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath(PortraitPlaceholder);
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath(PortraitPlaceholder);

    /// <summary>The Initiator's card placeholder (card_portraits/placeholders), for a missing portrait. Null = default card.png.</summary>
    protected virtual string? PortraitPlaceholder => null;

    /// <summary>The Partner's class. Null when any class can be the Partner.</summary>
    public abstract CharacterModel? PartnerCharacter { get; }

    /// <summary>The class whose pool has this card. Null for Colorless Team-Ups, which any class can initiate.</summary>
    public abstract CharacterModel? InitiatorCharacter { get; }

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override bool CanBeGeneratedInCombat => false;

    public override bool CanBeGeneratedByModifiers => false;

    public sealed override IEnumerable<CardKeyword> CanonicalKeywords => [DreamersKeywords.TeamUp, ..TeamUpKeywords];

    protected virtual IEnumerable<CardKeyword> TeamUpKeywords => [];

    /// <summary>The player who played the original card. Only set on the Partner's copy.</summary>
    public Player? Initiator { get; private set; }

    public bool IsPartnerCopy => Initiator != null;

    // The Initiator's play only hands out the copies, so it never needs a target.
    public override TargetType TargetType => IsPartnerCopy ? base.TargetType : TargetType.Self;

    // Shared by all the copies one play created, so playing one Exhausts the others.
    private List<TeamUpCard> _copies = [];

    protected override bool IsPlayable => Initiator is { } initiator
        ? initiator.Creature.IsAlive
        : TeamUpHelper.GetPartners(this, Owner).Any();

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (Initiator is { } initiator)
        {
            await ExhaustOtherCopies(choiceContext);
            await PlayTeamUpAnimations(initiator.Creature, Owner.Creature);
            await OnTeamUp(choiceContext, play, initiator, Owner);
            return;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        List<TeamUpCard> copies = [];
        foreach (var partner in TeamUpHelper.GetPartners(this, Owner).ToList())
        {
            var copy = (TeamUpCard)SlalMechanicsHelper.CreateCopyForPlayer(this, partner);
            copy.Initiator = Owner;
            copy._copies = copies;
            copy.AddKeyword(CardKeyword.Ethereal);
            if (!copy.Keywords.Contains(CardKeyword.Exhaust)) copy.AddKeyword(CardKeyword.Exhaust);
            PrepareCopy(copy, play);
            copy.OnBecamePartnerCopy();
            copies.Add(copy);
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        }
    }

    /// <summary>
    /// Called on the Initiator's card for each copy it hands out, with the Initiator's play (e.g. to pass on its X).
    /// </summary>
    protected virtual void PrepareCopy(TeamUpCard copy, CardPlay play)
    {
    }

    /// <summary>
    /// Called on the Partner's copy once it knows its Initiator, before it is added to the Partner's Hand.
    /// </summary>
    protected virtual void OnBecamePartnerCopy()
    {
    }

    /// <summary>
    /// The Team-Up effect, played from the Partner's copy.
    /// </summary>
    protected abstract Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner);

    private async Task ExhaustOtherCopies(PlayerChoiceContext choiceContext)
    {
        foreach (var copy in _copies.Where(c => c != this && c.Pile is { IsCombatPile: true } && c.Pile.Type != PileType.Exhaust).ToList())
        {
            await CardCmd.Exhaust(choiceContext, copy);
        }
    }

    // Attacks already animate their attacker (the Partner) through DamageCmd.
    private async Task PlayTeamUpAnimations(Creature initiator, Creature partner)
    {
        switch (Type)
        {
            case CardType.Attack:
                await CreatureCmd.TriggerAnim(initiator, "Attack", 0f);
                break;
            case CardType.Power:
                await CreatureCmd.TriggerAnim(initiator, "PowerUp", 0f);
                await CreatureCmd.TriggerAnim(partner, "PowerUp", partner.Player!.Character.PowerUpAnimDelay);
                break;
            default:
                await CreatureCmd.TriggerAnim(initiator, "Cast", 0f);
                await CreatureCmd.TriggerAnim(partner, "Cast", partner.Player!.Character.CastAnimDelay);
                break;
        }
    }
}
