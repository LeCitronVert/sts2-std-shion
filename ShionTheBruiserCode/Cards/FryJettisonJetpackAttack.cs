using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Retain. Deal 15 damage. Exhaust. If you Retain this card twice, transform it into Jet Pack.
/// The count goes down each time ("twice", then "once") and is kept if the card leaves the Hand.
/// </summary>
[Pool(typeof(TokenCardPool))]
public class FryJettisonJetpackAttack() : FryTheCommanderCard(0,
    CardType.Attack, CardRarity.Token,
    TargetType.AnyEnemy)
{
    public const int TurnsToTransform = 2;
    private const string RetainsKey = "Retains";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(15M, ValueProp.Move),
        new DynamicVar(RetainsKey, TurnsToTransform),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<FryJetPack>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .Execute(choiceContext);
    }

    // Not HasTurnEndInHandEffect/OnTurnEndInHand: the game moves the card to the Play pile before that hook and to
    // the Discard pile after it, which breaks Retain. BeforeFlush runs at end of turn while the Hand is still intact.
    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Pile?.Type != PileType.Hand) return;
        DynamicVars[RetainsKey].BaseValue -= 1;
        if (DynamicVars[RetainsKey].IntValue > 0 || CombatState is null) return;

        var jetPack = CombatState.CreateCard<FryJetPack>(Owner);
        if (IsUpgraded) CardCmd.Upgrade(jetPack);
        await CardCmd.Transform(this, jetPack);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5M); //todo : upgrade not specified
    }
}
