using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Gain 1 energy. Gain 1 (2) Dexterity. Gain Weak equal to the number of cards played this turn (this one included).
/// </summary>
public class SlalBlooper() : SlalTheEndlessCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new EnergyVar(1),
        new PowerVar<DexterityPower>(1),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("WeakAmount").WithMultiplier((card, _) => CardsPlayedThisTurn(card)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.ForEnergy(this),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<WeakPower>(),
    ];

    /// <summary>Cards the owner played this turn, counting this one (in Hand: as if played now).</summary>
    private static int CardsPlayedThisTurn(CardModel card)
    {
        if (card.CombatState is null) return 0;
        var started = CombatManager.Instance.History.CardPlaysStarted
            .Where(e => e.CardPlay.Card.Owner == card.Owner && e.HappenedThisTurn(card.CombatState))
            .ToList();
        // Once this play has started it is already in the list
        return started.Count + (started.Any(e => e.CardPlay.Card == card && card.Pile?.Type == PileType.Play) ? 0 : 1);
    }

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var creature = Owner.Creature;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await PowerCmd.Apply<DexterityPower>(choiceContext, creature, DynamicVars.Dexterity.BaseValue, creature, this);
        var weak = CardsPlayedThisTurn(this);
        if (weak > 0) await PowerCmd.Apply<WeakPower>(choiceContext, creature, weak, creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Dexterity.UpgradeValueBy(1);
    }
}
