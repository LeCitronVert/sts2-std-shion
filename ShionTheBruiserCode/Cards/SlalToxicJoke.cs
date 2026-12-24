using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Silent): your partner applies Poison equal to the enemy's Confusion. Ethereal (upgraded: no Ethereal). Exhaust.
/// The partner's copy is always Ethereal, like every Team-Up copy.
/// </summary>
public class SlalToxicJoke() : SlalTeamUpCard(2,
    CardType.Skill,
    TargetType.AnyEnemy)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<Silent>();

    protected override IEnumerable<CardKeyword> TeamUpKeywords => [CardKeyword.Ethereal, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("PoisonAmount").WithMultiplier((_, target) => target?.GetPowerAmount<Confusion>() ?? 0),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Confusion>(),
        HoverTipFactory.FromPower<PoisonPower>(),
    ];

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        ArgumentNullException.ThrowIfNull(play.Target);

        var confusion = play.Target.GetPowerAmount<Confusion>();
        if (confusion > 0) await PowerCmd.Apply<PoisonPower>(choiceContext, play.Target, confusion, partner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Ethereal);
    }
}
