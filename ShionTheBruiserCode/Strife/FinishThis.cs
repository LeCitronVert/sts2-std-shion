using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Given to every player when the Architect's 3rd Ring bar is emptied (since 2026-12-08, unnamed in the spec: "TODO").
/// At the start of each of their turns, after their other powers: they may Transform a card in their Hand into their
/// Finish This (<see cref="FinishThisCards.For"/>). With an empty Hand, it's added to their Hand instead.
/// </summary>
public sealed class StrifeTodo1 : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    // No icon of its own yet (MISSING_IMAGES.tsv): the Ring icon
    public override string CustomPackedIconPath => RingVisuals.RingIconPath;
    public override string CustomBigIconPath => RingVisuals.RingIconPath;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Transform)];

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Owner.IsDead || Owner.CombatState is not { } combatState) return;
        if (!StrifeArchitect.InArchitectFight(player)) return;

        var finish = combatState.CreateCard(FinishThisCards.For(player.Character), player);
        var hand = PileType.Hand.GetPile(player).Cards;
        if (hand.Count == 0)
        {
            Flash();
            await CardPileCmd.AddGeneratedCardToCombat(finish, PileType.Hand, player);
            return;
        }
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, 1);
        var picked = (await CardSelectCmd.FromHand(choiceContext, player, prefs, c => c is not FinishThisCard, this)).FirstOrDefault();
        if (picked == null) return;
        Flash();
        await CardCmd.Transform(picked, finish);
    }
}

/// <summary>Which Finish This each character gets, and the ancients' ones.</summary>
public static class FinishThisCards
{
    public const string FoolId = "FOOL";
    public const string GunvoltId = "STSGUNVOLTCOPEN-COPEN_GUNVOLT";

    /// <summary>That character's Finish This (canonical). Characters without one of their own get Final Blast.</summary>
    public static FinishThisCard For(CharacterModel character) => character switch
    {
        Ironclad => ModelDb.Card<FinishThisIronclad>(),
        Silent => ModelDb.Card<FinishThisSilent>(),
        Defect => ModelDb.Card<FinishThisDefect>(),
        Regent => ModelDb.Card<FinishThisRegent>(),
        Necrobinder => ModelDb.Card<FinishThisNecrobinder>(),
        Character.ShionTheBruiser => ModelDb.Card<FinishThisShion>(),
        SlalTheEndless => ModelDb.Card<FinishThisSlal>(),
        SeelsTheReckless => ModelDb.Card<FinishThisSeels>(),
        FryTheCommander => ModelDb.Card<FinishThisFry>(),
        _ when character.Id.Entry == FoolId => ModelDb.Card<FinishThisFool>(),
        _ when character.Id.Entry == GunvoltId => ModelDb.Card<FinishThisGunvolt>(),
        _ => ModelDb.Card<FinishThisGeneric>(),
    };

    /// <summary>The ancients' Finish This, in the order they join the finale.</summary>
    public static IReadOnlyList<FinishThisCard> Ancients =>
        [ModelDb.Card<FinishThisNeow>(), ModelDb.Card<FinishThisVakuu>(), ModelDb.Card<FinishThisTezcatara>()];
}

/// <summary>
/// Finish This (since 2026-12-08): a 0-cost card, one per character (art and line of their own), that ends the Act 4
/// Architect fight, multiplayer included. Playing it starts the finale (<see cref="StrifeFinale"/>). Final Blast keyword
/// ("Defeats the Architect."). Never found anywhere else: only made by <see cref="StrifeTodo1"/>.
/// </summary>
[Pool(typeof(TokenCardPool))]
public abstract class FinishThisCard() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    /// <summary>The art in images/card_portraits/finish_this/ (and big/finish_this/).</summary>
    protected abstract string ArtName { get; }

    public override string CustomPortraitPath => $"finish_this/{ArtName}.png".BigCardImagePath();
    public override string PortraitPath => $"finish_this/{ArtName}.png".CardImagePath();
    public override string BetaPortraitPath => PortraitPath;

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DreamersKeywords.FinalBlast];

    /// <summary>
    /// For a character who isn't in the party (made for the finale, visual only): its variant, picked by the finale
    /// instead of from the owner (Shion: Berserk; Copen and Gunvolt: berserk Gunvolt Tagged-In). Null: from the owner.
    /// </summary>
    public bool? FinaleVariant { get; set; }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (StrifeArchitect.Of(Owner) is not { } architect) return;
        await StrifeFinale.Play(this, architect);
    }
}

/// <summary>Display-only 0/1 var computed from the card (its owner's state), for "{Key:cond:>0?a|b}" lines.</summary>
public sealed class FinishThisStateVar(string key, Func<CardModel, bool> predicate) : DynamicVar(key, 0)
{
    private bool _on;

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
    {
        _on = SafeCheck(card);
        PreviewValue = _on ? 1 : 0;
    }

    private bool SafeCheck(CardModel card)
    {
        try { return predicate(card); }
        catch (InvalidOperationException) { return false; }
        catch (NullReferenceException) { return false; }
    }

#if !STS2_BETA // beta formats from PreviewValue, which UpdateCardPreview sets
    protected override decimal GetBaseValueForIConvertible() => _on ? 1 : 0;
#endif
}

public sealed class FinishThisIronclad : FinishThisCard { protected override string ArtName => "fell_cleave"; }
public sealed class FinishThisSilent : FinishThisCard { protected override string ArtName => "dark_shroud"; }
public sealed class FinishThisDefect : FinishThisCard { protected override string ArtName => "screen_of_death"; }
public sealed class FinishThisRegent : FinishThisCard { protected override string ArtName => "my_judgement"; }
public sealed class FinishThisNecrobinder : FinishThisCard { protected override string ArtName => "his_revenge"; }
public sealed class FinishThisSlal : FinishThisCard { protected override string ArtName => "form_form"; }
public sealed class FinishThisSeels : FinishThisCard { protected override string ArtName => "to_pieces"; }
public sealed class FinishThisFry : FinishThisCard { protected override string ArtName => "battle_cry"; }
public sealed class FinishThisFool : FinishThisCard { protected override string ArtName => "death_volley"; }
public sealed class FinishThisGeneric : FinishThisCard { protected override string ArtName => "final_blast"; }

/// <summary>Shion's: its line and art change while she's Berserk.</summary>
public sealed class FinishThisShion : FinishThisCard
{
    private const string BerserkArtName = "meteor_crash_berserk";
    internal static string BerserkArt => $"finish_this/{BerserkArtName}.png".CardImagePath();

    protected override string ArtName => OwnerBerserk(this) ? BerserkArtName : "meteor_crash";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new FinishThisStateVar("Berserk", OwnerBerserk)];

    private static bool OwnerBerserk(CardModel card) =>
        card is FinishThisCard { FinaleVariant: { } variant } ? variant :
        card.IsMutable && card.Owner?.Creature is { CombatState: not null } creature
                       && creature.Player?.Character is Character.ShionTheBruiser
                       && ShionMechanicsHelper.IsBerserk(creature, ignoreDefensive: true);
}

/// <summary>Copen and Gunvolt's: its line depends on who's Tagged-In.</summary>
public sealed class FinishThisGunvolt : FinishThisCard
{
    protected override string ArtName => "final_x_shredder";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new FinishThisStateVar("GunvoltIn", GunvoltIn)];

    private static bool GunvoltIn(CardModel card) =>
        card is FinishThisCard { FinaleVariant: { } variant } ? variant :
        card.IsMutable && card.Owner is { } player && GunvoltFinaleInterop.IsGunvoltTaggedIn(player);
}

/// <summary>The ancients' Finish This: Ancient rarity, base game art.</summary>
public abstract class AncientFinishThisCard : FinishThisCard
{
    public override CardRarity Rarity => CardRarity.Ancient;

    protected override string ArtName => "";
    protected abstract CardModel ArtSource { get; }

    public override string CustomPortraitPath => ArtSource.PortraitPath;
    public override string PortraitPath => ArtSource.PortraitPath;
}

public sealed class FinishThisNeow : AncientFinishThisCard { protected override CardModel ArtSource => ModelDb.Card<NeowsFury>(); }
public sealed class FinishThisVakuu : AncientFinishThisCard { protected override CardModel ArtSource => ModelDb.Card<Apparition>(); }
public sealed class FinishThisTezcatara : AncientFinishThisCard { protected override CardModel ArtSource => ModelDb.Card<BrightestFlame>(); }
