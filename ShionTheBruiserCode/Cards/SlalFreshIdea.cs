using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Variables;
using Random = ShionTheBruiser.ShionTheBruiserCode.Powers.Random;
using MegaCrit.Sts2.Core.HoverTips;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Always Novel. Transform a card in your Hand (chosen) into a random non-Rare card (Creative Spirit: any rarity). Exhaust.
/// Upgraded: into a random Uncommon card instead (Creative Spirit: non-Common), never a token.
/// Shows what Streetlight Form (energy, if it has a charge left this turn) and Crypted Lore (Confuse count) will add.
/// </summary>
[Pool(typeof(TokenCardPool))]
public class SlalFreshIdea(): SlalTheEndlessCard(0,
    CardType.Skill, CardRarity.Token,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [SlalCardKeywords.AlwaysNovel, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new InCombatPowerAmountVar<CreativeSpirit>("InCombatHasCreativeSpirit"),
        new InCombatPowerAmountVar<CryptedLore>("InCombatCryptedLore"),
        new EnergyVar(StreetLightForm.EnergyAmount),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("StreetLightEnergy").WithMultiplier((card, _) =>
            card.CombatState != null && card.Owner.Creature.GetPower<StreetLightForm>() is { HasChargeLeft: true } ? 1 : 0),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Novel),
        HoverTipFactory.Static(StaticHoverTip.Transform),
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var card = this;
        
        await CreatureCmd.TriggerAnim(card.Owner.Creature, "Cast", card.Owner.Character.CastAnimDelay);

        var chosenCards = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
            null,
            card
        )).ToList();

        if (chosenCards.Count == 0) return;
        
        // Slal's generable tokens (Bumper, Ventilator, Squeaky Squirrel Form...) can also be created.
        // Tokens live in the TokenCardPool, so they are added separately from the regular options.
        // Fresh Idea+: Uncommon only (Uncommon or Rare with Creative Spirit), no tokens.
        var cardOptions = IsUpgraded
            ? SlalMechanicsHelper.GetRandomCardOptions(Owner)
                .Where(c => c.CanBeGeneratedInCombat && (c.Rarity == CardRarity.Uncommon
                    || (c.Rarity == CardRarity.Rare && Owner.Creature.HasPower<CreativeSpirit>())))
                .ToList()
            : SlalMechanicsHelper.GetRandomCardOptions(Owner)
                .Concat(ModelDb.CardPool<TokenCardPool>().GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
                .Where(c => c.CanBeGeneratedInCombat && c is not SlalFreshIdea && (
                    SlalMechanicsHelper.HasRandomCardRarity(Owner, c)
                    || (c.Rarity == CardRarity.Token && SlalMechanicsHelper.IsNativeToSlal(c))))
                .ToList();
        
        await CardCmd.Transform(
            chosenCards.Select(c => new CardTransformation(c, cardOptions)),
            Owner.RunState.Rng.CombatCardSelection
        );
    }

    protected override void OnUpgrade()
    {
    }
}