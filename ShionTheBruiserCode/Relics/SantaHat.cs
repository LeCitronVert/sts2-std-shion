using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Cosmo. The first time you would add a Curse to your Deck, gain an upgraded card reward from any character instead
/// (since 2026-12-17; the Curse was just ignored before). In combat, the reward comes with the fight's rewards.
/// </summary>
public class SantaHat : CosmoRelic
{
    private const int CardCount = 3;

    public override CosmoAvailability CosmoAvailability => CosmoAvailability.Always;

    private bool _wasUsed;

    public override bool IsUsedUp => _wasUsed;

    [SavedProperty]
    public bool WasUsed
    {
        get => _wasUsed;
        set
        {
            AssertMutable();
            _wasUsed = value;
            if (_wasUsed) Status = RelicStatus.Disabled;
        }
    }

    public override bool ShouldAddToDeck(CardModel card) =>
        WasUsed || card.Owner != Owner || card.Type != CardType.Curse;

    public override async Task AfterAddToDeckPrevented(CardModel card)
    {
        Flash();
        // First, so a Curse added while the reward is open isn't stopped too
        WasUsed = true;

        var reward = CreateReward();
        if (CombatManager.Instance.IsInProgress && Owner.RunState.CurrentRoom is CombatRoom room)
        {
            room.AddExtraReward(Owner, reward);
            return;
        }
        await RewardsCmd.OfferCustom(Owner, [reward]);
    }

    private CardReward CreateReward()
    {
        var pools = ModelDb.AllCharacters.Select(c => c.CardPool).DistinctBy(p => p.Id).ToList();
        var options = CardCreationOptions.ForNonCombatWithDefaultOdds(pools, c => TeamUpHelper.IsPlayableByOwner(c, Owner))
            .WithFlags(CardCreationFlags.NoCardPoolModifications);
        var reward = new CardReward(options, CardCount, Owner);
        // Also runs after a reroll
        reward.AfterGenerated += () =>
        {
            foreach (var offered in reward.Cards.Where(c => c.IsUpgradable).ToList()) CardCmd.Upgrade(offered, CardPreviewStyle.None);
        };
        return reward;
    }
}
