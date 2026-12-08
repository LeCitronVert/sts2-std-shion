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
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enchantments;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Event card. Look at 3 random cards in your Draw Pile: choose 1 to make free to play this combat, the other two are
/// Exhausted. Costs 1 (0).
/// </summary>
public class SeelsGamblingAddiction() : SeelsTheRecklessCard(1,
    CardType.Skill, CardRarity.Event,
    TargetType.Self)
{
    public const int CardsShown = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(CardsShown)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var options = PileType.Draw.GetPile(Owner).Cards.ToList()
            .TakeRandom(DynamicVars.Cards.IntValue, Owner.RunState.Rng.CombatCardSelection)
            .ToList();
        if (options.Count == 0) return;

        var chosen = (await CardSelectCmd.FromSimpleGrid(choiceContext, options, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        chosen?.SetToFreeThisCombat();

        foreach (var other in options.Where(c => c != chosen && c.Pile?.Type == PileType.Draw).ToList())
        {
            await CardCmd.Exhaust(choiceContext, other);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
