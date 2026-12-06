using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Power for Creative Spirit card. Adds Fresh Ideas (one per stack) to hand at start of turn and allows Fresh Ideas to transform to Rare cards.
/// </summary>
public class CreativeSpirit : ShionTheBruiserPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<SlalFreshIdea>(),
        HoverTipFactory.Static(StaticHoverTip.Transform),
    ];
    
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        
        if (Owner.CombatState is not { } combatState) return;

        Flash();
        for (var i = 0; i < Amount; i++)
        {
            await CardPileCmd.AddGeneratedCardToCombat(combatState.CreateCard<SlalFreshIdea>(player), PileType.Hand, player);
        }
    }
}



