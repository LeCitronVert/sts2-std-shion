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
/// Team Blast. Apply 3 (4) Shrink to ALL enemies. For 3 (4) turns, ALL players have 3 (4) Strength and 3 (4) Dexterity
/// (<see cref="MechaExpansion"/> takes them back).
/// </summary>
public class FryMechaExpansionPack() : FryTheCommanderCard(2,
    CardType.Skill, CardRarity.Rare,
    TargetType.AllAllies)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DreamersKeywords.TeamBlast];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<ShrinkPower>(3M),
        new DynamicVar("Turns", 3M),
        new PowerVar<StrengthPower>(3M),
        new PowerVar<DexterityPower>(3M),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<ShrinkPower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var owner = Owner.Creature;
        if (CombatState is not null)
        {
            await PowerCmd.Apply<ShrinkPower>(choiceContext, CombatState.HittableEnemies.ToList(), DynamicVars["ShrinkPower"].BaseValue, owner, this);
            foreach (var player in CombatState.GetTeammatesOf(owner).Where(c => c.IsPlayer && c.IsAlive).ToList())
            {
                await MechaExpansion.Apply(choiceContext, player, DynamicVars["Turns"].IntValue,
                    DynamicVars.Strength.IntValue, DynamicVars.Dexterity.IntValue, owner, this);
            }
        }
        await DreamersMechanicsHelper.ExhaustAllTeamBlasts(choiceContext, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["ShrinkPower"].UpgradeValueBy(1M);
        DynamicVars["Turns"].UpgradeValueBy(1M);
        DynamicVars.Strength.UpgradeValueBy(1M);
        DynamicVars.Dexterity.UpgradeValueBy(1M);
    }
}
