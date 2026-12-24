using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Team-Up (Seels): ALL your Status cards lose Unplayable and cost 0. The Status cards in both Hands that aren't enchanted get Sown 1.
/// Exhaust (upgraded: no Exhaust).
/// </summary>
public class SlalSlimeCataplasm() : SlalTeamUpCard(1,
    CardType.Skill,
    TargetType.Self)
{
    public override CharacterModel PartnerCharacter => ModelDb.Character<SeelsTheReckless>();

    protected override IEnumerable<CardKeyword> TeamUpKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Sown", 1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Sown>(DynamicVars["Sown"].IntValue);

    protected override Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        foreach (var status in (initiator.PlayerCombatState?.AllCards ?? []).Where(c => c.Type == CardType.Status).ToList())
        {
            if (status.Keywords.Contains(CardKeyword.Unplayable)) status.RemoveKeyword(CardKeyword.Unplayable);
            status.EnergyCost.SetCustomBaseCost(0);
        }

        foreach (var player in new[] { initiator, partner })
        {
            foreach (var status in PileType.Hand.GetPile(player).Cards
                         .Where(c => c.Type == CardType.Status && c.Enchantment is null).ToList())
            {
                SeelsMechanicsHelper.ForceEnchant<Sown>(status, DynamicVars["Sown"].BaseValue);
            }
        }
        return Task.CompletedTask;
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}
