using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Chaos Emeralds shrine's three choices (<see cref="StrifeShrine"/>), as relics like other Ancients' options:
/// Bundle of Rings, Gift from the Chao Garden, Commander's Stash.
/// </summary>
[Pool(typeof(EventRelicPool))]
public abstract class StrifeShrineOption : ShionTheBruiserRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
}

/// <summary>Bundle of Rings: whenever you play a card, gain 1 Ring.</summary>
public class BundleOfRings : StrifeShrineOption
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Rings", 1M)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<Rings>()];

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner || Owner.Creature.IsDead) return;
        Flash();
        await Rings.Gain(context, Owner.Creature, DynamicVars["Rings"].BaseValue);
    }
}

/// <summary>
/// Gift from the Chao Garden: upon pickup, an upgraded Rare card reward (choose 1 of 3 of your character's, or skip).
/// Team-Ups are only offered when the team has their Partner's class (this pool doesn't go through TeamUpLootPatch).
/// </summary>
public class GiftFromTheChaoGarden : StrifeShrineOption
{
    public const int Choices = 3;

    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        var pool = new CardCreationOptions([Owner.Character.CardPool], CardCreationSource.Other, CardRarityOddsType.Uniform,
                c => c.Rarity == CardRarity.Rare && TeamUpHelper.IsPlayableByOwner(c, Owner))
            .GetPossibleCards(Owner)
            .OrderBy(c => c.Id)
            .ToList();

        var rng = Owner.PlayerRng.Rewards;
        List<CardModel> choices = [];
        while (choices.Count < Choices && pool.Count > 0)
        {
            var card = rng.NextItem(pool)!;
            pool.Remove(card);
            var choice = Owner.RunState.CreateCard(card, Owner);
            if (choice.IsUpgradable) CardCmd.Upgrade(choice);
            choices.Add(choice);
        }
        if (choices.Count == 0) return;

        var chosen = await CardSelectCmd.FromChooseACardScreen(new BlockingPlayerChoiceContext(), choices, Owner, canSkip: true);
        if (chosen != null) CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(chosen, PileType.Deck));
    }
}

/// <summary>
/// Commander's Stash: upon pickup, obtain a random Rare relic, then brew 5 Rare potions (like Cauldron: a rewards screen of
/// 5 Rare potions to take, swap or leave).
/// </summary>
public class CommandersStash : StrifeShrineOption
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Potions", 5M)];

    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare).ToMutable(), Owner);

        var rarePotions = PotionFactory.GetPotionOptions(Owner).Where(p => p.Rarity == PotionRarity.Rare).OrderBy(p => p.Id).ToList();
        if (rarePotions.Count == 0) return;
        var rng = Owner.PlayerRng.Rewards;
        List<Reward> rewards = [];
        for (var i = 0; i < DynamicVars["Potions"].IntValue; i++)
        {
            rewards.Add(new PotionReward(rng.NextItem(rarePotions)!.ToMutable(), Owner));
        }
        await RewardsCmd.OfferCustom(Owner, rewards);
    }
}
