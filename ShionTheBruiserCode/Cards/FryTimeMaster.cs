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
/// Spell - Overheating 2. Hurry up. ALL enemies lose 2 (3) Strength this turn. Gain 2 (3) Strength this turn.
/// </summary>
public class FryTimeMaster() : FrySpellCard(0,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.AllEnemies)
{
    public override int CanonicalStarCost => 2;

    protected override int BaseOverheating => 2;

    protected override IEnumerable<CardKeyword> ExtraKeywords => [FryCardKeywords.HurryUp];

    protected override IEnumerable<DynamicVar> CardVars => [new PowerVar<StrengthPower>(2M)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnCardPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await FryMechanicsHelper.HurryUp(choiceContext, Owner.Creature);
        if (CombatState is null) return;
        var amount = DynamicVars.Strength.BaseValue;
        await PowerCmd.Apply<TimeMasterStrengthDown>(choiceContext, CombatState.HittableEnemies.ToList(), amount, Owner.Creature, this);
        await PowerCmd.Apply<TimeMasterStrength>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(1M);
    }
}
