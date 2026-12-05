using BaseLib.Abstracts;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Whenever you play a Novel card, gain X Focus this turn.
/// The card is checked before it resolves (Novel is removed when played); the Focus comes after it resolves.
/// Repeated plays of the same card (Echo Form...) count once.
/// </summary>
public class PinwheelForm : SlalTheEndlessPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SlalCardKeywords.Novel),
        HoverTipFactory.FromPower<FocusPower>(),
    ];

    private class Data
    {
        public readonly HashSet<CardModel> pending = [];
    }

    protected override object InitInternalData() => new Data();

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player && cardPlay.IsFirstInSeries && SlalMechanicsHelper.IsNovel(cardPlay.Card))
        {
            GetInternalData<Data>().pending.Add(cardPlay.Card);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!cardPlay.IsLastInSeries || !GetInternalData<Data>().pending.Remove(cardPlay.Card) || Owner.IsDead) return;

        Flash();
        await PowerCmd.Apply<PinwheelFormFocus>(choiceContext, Owner, Amount, Owner, null);
    }
}

/// <summary>Pinwheel Form: Focus until the end of the turn.</summary>
public class PinwheelFormFocus : CustomTemporaryPowerModelWrapper<SlalPinwheelForm, FocusPower>;
