using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (anyone): Seels Blood Bends X. Add 1 Slash with Maim 1 into you and your partner's Hands, and X more into your
/// Draw Piles. Exhaust. Costs 2 (1).
/// </summary>
public class SeelsScratchinPals() : SeelsTeamUpCard(2,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel? PartnerCharacter => null;

    protected override IEnumerable<CardKeyword> TeamUpKeywords => [CardKeyword.Exhaust, SeelsCardKeywords.BloodBend];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Slashes", 1),
        new DynamicVar("SlashMaim", 1),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("DrawSlashes").WithMultiplier((card, _) => ((SeelsScratchinPals)card).PreviewX()),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Blood>(),
        HoverTipFactory.FromCard<SeelsSlash>(),
        HoverTipFactory.FromKeyword(SeelsCardKeywords.Maim),
    ];

    /// <summary>Preview only: Seels' Blood, from either side.</summary>
    private int PreviewX() => CombatState is null
        ? 0
        : SeelsMechanicsHelper.ModifyBloodBendX(this, SeelsMechanicsHelper.GetBlood((Initiator ?? Owner).Creature));

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        var x = await SeelsMechanicsHelper.BloodBend(choiceContext, initiator, this);
        foreach (var player in new[] { initiator, partner })
        {
            await AddMaimSlashes(player, DynamicVars["Slashes"].IntValue, PileType.Hand);
            await AddMaimSlashes(player, x, PileType.Draw);
        }
    }

    private async Task AddMaimSlashes(Player player, int amount, PileType pile)
    {
        if (amount <= 0 || player.Creature.CombatState is null) return;
        var slashes = Enumerable.Range(0, amount).Select(_ => SeelsMechanicsHelper.CreateSlash(player, false)).ToList();
        foreach (var slash in slashes)
        {
            MaimHelper.AddMaim(slash, DynamicVars["SlashMaim"].IntValue);
        }
        CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardsToCombat(slashes, pile, player, CardPilePosition.Random));
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
