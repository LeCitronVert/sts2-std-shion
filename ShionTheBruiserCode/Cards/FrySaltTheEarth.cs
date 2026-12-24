using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Overheating 1. 0 Stars. Request a Valkyr Strike in 2 and 4 (2, 4 and 6) turns.
/// </summary>
public class FrySaltTheEarth() : FryOverheatingCard(0,
    CardType.Skill, CardRarity.Common,
    TargetType.AllEnemies)
{
    protected override int BaseOverheating => 1;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.Request, FryCardKeywords.ValkyrStrike];

    private int[] Requests => IsUpgraded ? [2, 4, 6] : [2, 4];

    protected override Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play) =>
        FryMechanicsHelper.RequestValkyrStrikes(choiceContext, this, Requests);

    protected override void OnUpgrade()
    {
    }
}
