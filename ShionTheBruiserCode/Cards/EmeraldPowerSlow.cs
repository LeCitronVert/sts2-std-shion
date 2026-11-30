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
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Yellow Chaos Emerald Burst (Emerald Power, 1-cost Power). Since 2026-11-30: apply Slow to all enemies this turn, and add
/// 30% (50%) to their Slow (3 / 5 cards' worth, see <see cref="EmeraldSlowBurst"/>).
/// </summary>
[Pool(typeof(TokenCardPool))]
public class EmeraldPowerSlow() : EmeraldPowerCard(1, TargetType.Self)
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Yellow;

    /// <summary>Slow bonus in percent (each 10% = one card played).</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SlowBonus", 30M)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<SlowPower>()];

    protected override async Task OnEmeraldPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var creature = Owner.Creature;
        if (creature.CombatState is not { } combatState) return;
        await PowerCmd.Apply<EmeraldSlowBurst>(choiceContext, creature, 1m, creature, this);
        if (creature.GetPower<EmeraldSlowBurst>() is not { } burst) return;
        var bonus = (int)(DynamicVars["SlowBonus"].BaseValue / 10M);
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            await burst.SlowDown(choiceContext, enemy, bonus, this);
        }
        // Enemies 0.8x, you 1.3x, until your next turn
        Visuals.EmeraldBurstVfx.StartSlow(creature);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["SlowBonus"].UpgradeValueBy(20M);
    }
}
