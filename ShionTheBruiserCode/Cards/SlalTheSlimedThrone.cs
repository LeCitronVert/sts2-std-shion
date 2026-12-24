using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Regent): put ALL your partner's Exhausted Minion cards into their Hand. Gain a Star for each card put into their
/// Hand this way (the ones that don't fit go to the Discard Pile and don't count). Exhaust (upgraded: no Exhaust).
/// </summary>
public class SlalTheSlimedThrone() : SlalTeamUpCard(1,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Regent>();

    protected override IEnumerable<CardKeyword> TeamUpKeywords => [CardKeyword.Exhaust];

    private static List<CardModel> ExhaustedMinions(Player player) =>
        PileType.Exhaust.GetPile(player).Cards.Where(c => c.Tags.Contains(CardTag.Minion)).ToList();

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var returned = 0;
        foreach (var minion in ExhaustedMinions(partner))
        {
            await CardPileCmd.Add(minion, PileType.Hand);
            if (minion.Pile?.Type == PileType.Hand) returned++;
        }
        if (returned > 0) await PlayerCmd.GainStars(returned, initiator);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}
