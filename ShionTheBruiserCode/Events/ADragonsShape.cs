using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// A Dragon's Shape. Only with the Euden mod (EudenThePrince), playing as Shion: in multiplayer, everyone has to be, since an
/// event is shown to the whole party. Any act.
/// - Gentle: add Andromeda to your Deck. - Fierce: add Renegade Queen to your Deck. Both are the Euden mod's cards
///   (<see cref="EudenInterop"/>).
/// </summary>
public sealed class ADragonsShape : DreamersEventModel
{
    public override bool IsAllowed(IRunState runState) =>
        EudenInterop.Andromeda != null && EudenInterop.RenegadeQueen != null
        && runState.Players.All(player => player.Character is Character.ShionTheBruiser);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option("GENTLE", EudenInterop.Andromeda),
        Option("FIERCE", EudenInterop.RenegadeQueen),
    ];

    private EventOption Option(string key, CardModel? card) =>
        new(this, () => Choose(key, card), $"{Id.Entry}.pages.INITIAL.options.{key}", card == null ? [] : [HoverTipFactory.FromCard(card)]);

    private async Task Choose(string key, CardModel? canonical)
    {
        var player = Owner!;
        if (canonical != null)
        {
            var card = player.RunState.CreateCard(canonical, player);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
        }
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.{key}.description"));
    }
}
