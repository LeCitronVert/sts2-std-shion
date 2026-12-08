using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// The first X Slimed you play from your Hand each turn grant 1 energy (auto-played ones don't count).
/// </summary>
public class AppleJuiceStocks : SlalFirstPlaysEachTurnPower
{
    public const int EnergyAmount = 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Slimed>(),
        HoverTipFactory.ForEnergy(this),
    ];

    protected override bool ShouldTrigger(CardPlay cardPlay) => cardPlay.Card is Slimed && !cardPlay.IsAutoPlay;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, CardPlay cardPlay, Player player)
    {
        await PlayerCmd.GainEnergy(EnergyAmount, player);
    }
}

/// <summary>
/// Apple Juice Stocks: while it still has a charge this turn, the Slimed in its owner's Hand show
/// "Apple Juice Stocks: Gain [energy]." under their text. Pure read.
/// </summary>
[HarmonyPatch]
public static class AppleJuiceSlimedTextPatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(CardModel))
            .First(m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);

    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref string __result)
    {
        if (__instance is not Slimed || __instance.CombatState is null || __instance.Pile?.Type != PileType.Hand) return;
        if (__instance.Owner?.Creature?.GetPower<AppleJuiceStocks>() is not { DisplayAmount: > 0 }) return;

        var line = new LocString("cards", "SHIONTHEBRUISER-SLAL_APPLE_JUICE_STOCKS.slimedText");
        line.Add("energyPrefix", EnergyIconHelper.GetPrefix(__instance.Owner.Character.CardPool));
        __result += "\n" + line.GetFormattedText();
    }
}
