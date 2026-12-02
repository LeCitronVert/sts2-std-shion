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
/// Green Chaos Emerald Burst (Emerald Power, 2-cost Power, since 2026-12-02): gain 1 energy per Chaos Vine in your Exhaust
/// Pile. This turn, whenever you play a card, draw 1 (2) cards (<see cref="EmeraldIvyBurst"/>).
/// </summary>
[Pool(typeof(TokenCardPool))]
public class EmeraldPowerIvy() : EmeraldPowerCard(2, TargetType.Self)
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Green;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new EnergyVar(1),
        new CardsVar(1),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("Vines").WithMultiplier((card, _) => CountExhaustedVines(card) * card.DynamicVars.Energy.IntValue),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<ChaosVine>()];

    public static int CountExhaustedVines(CardModel card) =>
        card.CombatState is null ? 0 : PileType.Exhaust.GetPile(card.Owner).Cards.Count(c => c is ChaosVine);

    protected override async Task OnEmeraldPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var creature = Owner.Creature;
        var vines = CountExhaustedVines(this);
        if (vines > 0) await PlayerCmd.GainEnergy(vines * DynamicVars.Energy.IntValue, Owner);
        await PowerCmd.Apply<EmeraldIvyBurst>(choiceContext, creature, DynamicVars.Cards.BaseValue, creature, this);
        // Phantasmal Gardeners gnawing at the enemies' feet while the Burst lasts
        Visuals.EmeraldBurstVfx.StartIvyGardeners(creature);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
