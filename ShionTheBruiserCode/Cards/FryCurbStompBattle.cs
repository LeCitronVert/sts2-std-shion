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
/// Request 8 Valkyr Strikes in 6 turns. Costs 2 (1).
/// </summary>
public class FryCurbStompBattle() : FryTheCommanderCard(2,
    CardType.Skill, CardRarity.Rare,
    TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [FryCardKeywords.Request, FryCardKeywords.ValkyrStrike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Request", 6M),
        new DynamicVar("Strikes", 8M),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play) =>
        FryMechanicsHelper.RequestValkyrStrikes(choiceContext, this, [DynamicVars["Request"].IntValue], DynamicVars["Strikes"].IntValue);

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
