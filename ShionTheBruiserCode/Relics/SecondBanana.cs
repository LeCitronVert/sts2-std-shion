using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Chaos Lesson event, Seels. The second card you play each turn is played an additional time, but Exhausted.
/// </summary>
[Pool(typeof(EventRelicPool))]
public class SecondBanana : SeelsTheRecklessRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    /// <summary>Asked before the card's play starts: it isn't in the history yet, and neither are its replays.</summary>
    private bool IsSecondCard(CardModel card) =>
        card.Owner == Owner && card.CombatState is { } combat
        && CombatManager.Instance.History.CardPlaysStarted.Count(e =>
            e.Actor == Owner.Creature && e.CardPlay.IsFirstInSeries && e.HappenedThisTurn(combat)) == 1;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        IsSecondCard(card) ? playCount + 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        Flash();
        return Task.CompletedTask;
    }

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources,
        CardLocation cardLocation) =>
        // Powers and copies that vanish still do
        cardLocation.pileType != PileType.None && IsSecondCard(card) ? cardLocation with { pileType = PileType.Exhaust } : cardLocation;
}
