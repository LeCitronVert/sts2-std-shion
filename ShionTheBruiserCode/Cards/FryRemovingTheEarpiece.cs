using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Gain 2 (3) Strength per Requested counter and Recon. Lose ALL your Requested counters and Recon. Exhaust.
/// </summary>
public class FryRemovingTheEarpiece() : FryTheCommanderCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<StrengthPower>(2M),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("StrengthAmount").WithMultiplier((card, _) => Count(card.Owner.Creature) * card.DynamicVars.Strength.BaseValue),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(FryCardKeywords.Request),
        HoverTipFactory.FromPower<Recon>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    /// <summary>Requested counters plus Recon.</summary>
    private static int Count(Creature creature) => FryMechanicsHelper.GetRequests(creature).Count + FryMechanicsHelper.GetRecon(creature);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var creature = Owner.Creature;
        var count = Count(creature);
        if (count > 0)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, creature, count * DynamicVars.Strength.BaseValue, creature, this);
        }
        foreach (var request in FryMechanicsHelper.GetRequests(creature))
        {
            await request.Cancel();
        }
        await FryMechanicsHelper.LoseAllRecon(creature);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(1M);
    }
}
