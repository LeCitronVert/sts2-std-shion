using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Shion): your partner Mimics 3. Choose 1 of 3 Shion cards to add into your Hand (upgraded: the cards are upgraded).
/// </summary>
public class SlalBorrowFrown() : SlalTeamUpCard(1,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Character.ShionTheBruiser>();

    protected override HashSet<CardTag> CanonicalTags => [SlalCardTags.Mimic];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(SlalCardKeywords.Mimic)];

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        await SlalMechanicsHelper.Mimic(choiceContext, partner, DynamicVars.Cards.IntValue, IsUpgraded);

        // Slal chooses during the partner's play: the game wants a blocking context when the chooser doesn't own the action
        await SlalMechanicsHelper.ChooseCardToAddToHand(new BlockingPlayerChoiceContext(), initiator,
            SlalMechanicsHelper.GetCardsFromPools(initiator, [ModelDb.CardPool<ShionTheBruiserCardPool>()]),
            DynamicVars.Cards.IntValue, IsUpgraded);
    }

    protected override void OnUpgrade()
    {
        // The cards are upgraded (IsUpgraded above)
    }
}
