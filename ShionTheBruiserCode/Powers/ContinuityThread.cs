using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// At the end of your turn, Flashback instead plays any card of your choice from your Discard Pile for each Flashback,
/// and Exhausts them (the choice and the plays are in <see cref="Helper.SlalMechanicsHelper.PlayFromFlashback"/>).
/// </summary>
public class ContinuityThread : SlalTheEndlessPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Flashback>(),
    ];

    private LocString Prompt(int count)
    {
        var prompt = SelectionScreenPrompt;
        prompt.Add("Cards", count);
        return prompt;
    }

    public async Task<List<CardModel>> SelectCardsForFlashback(PlayerChoiceContext choiceContext, Player player, int count, Func<CardModel, bool> filter)
    {
        Flash();
        return (await CardSelectCmd.FromCombatPile(
            choiceContext,
            PileType.Discard.GetPile(player),
            player,
            new CardSelectorPrefs(Prompt(count), count),
            filter
        )).ToList();
    }
}
