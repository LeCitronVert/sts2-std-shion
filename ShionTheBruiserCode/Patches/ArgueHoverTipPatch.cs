using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Patches;

/// <summary>
/// Wherever the Argue keyword's hover tip is shown (cards and powers), the Bad Faith tooltip is shown right after it.
/// </summary>
[HarmonyPatch]
public static class ArgueHoverTipPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
    public static void CardPostfix(ref IEnumerable<IHoverTip> __result) => __result = AddBadFaith(__result);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.HoverTips), MethodType.Getter)]
    public static void PowerPostfix(ref IEnumerable<IHoverTip> __result) => __result = AddBadFaith(__result);

    private static IEnumerable<IHoverTip> AddBadFaith(IEnumerable<IHoverTip> tips)
    {
        var list = tips.ToList();
        var argueId = HoverTipFactory.FromKeyword(FryCardKeywords.Argue).Id;
        var index = list.FindIndex(t => t.Id == argueId);
        if (index < 0) return list;
        var badFaith = HoverTipFactory.FromPower<BadFaith>();
        if (list.All(t => t.Id != badFaith.Id)) list.Insert(index + 1, badFaith);
        return list;
    }
}
