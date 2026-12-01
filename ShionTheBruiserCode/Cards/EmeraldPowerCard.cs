using ShionTheBruiser.ShionTheBruiserCode.Strife;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Base class of the Chaos Emerald cards (all Powers): each one is its emerald's Burst. The Emerald Power keyword: that
/// emerald's passive (<see cref="EmeraldPassive"/>) turns off from the start of your next turn; always Retained.
/// Since 2026-11-30 they give no Rings, and they're shuffled into the Draw Pile at the start of each fight again
/// (<see cref="Relics.ChaosEmeraldRelic"/>), except in the Act 4 Architect fight, where they're only picked from the
/// Emerald wheel (<see cref="Strife.EmeraldWheel"/>), each once per fight, into your Hand. They cost energy, except when
/// picked in Super Form, which makes that copy free.
/// Water's copies and the "first card / Power you play" passives skip Emerald Powers.
/// </summary>
public abstract class EmeraldPowerCard(int cost, TargetType target) :
    ShionTheBruiserCard(cost, CardType.Power, CardRarity.Token, target)
{
    public abstract ChaosEmeraldColor Color { get; }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DreamersKeywords.EmeraldPower];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    /// <summary>Picked from the Emerald wheel in Super Form: free to play. Set on every client by the wheel's action.</summary>
    public bool FromWheel { get; set; }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || !FromWheel) return false;
        modifiedCost = 0m;
        return true;
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var creature = Owner.Creature;
        EmeraldPassive.Get(creature, Color)?.TurnOffNextTurn();
        await OnEmeraldPlay(choiceContext, play);
    }

    protected abstract Task OnEmeraldPlay(PlayerChoiceContext choiceContext, CardPlay play);
}

/// <summary>Emerald Powers are always Retained (see <see cref="EmeraldPowerCard"/>).</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.ShouldRetainThisTurn), MethodType.Getter)]
public static class EmeraldPowerRetainPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref bool __result)
    {
        if (__instance is EmeraldPowerCard) __result = true;
    }
}

/// <summary>
/// The Emerald Power keyword's tooltip only mentions the Architect / Super Form in Act 4 (since 2026-12-01): its
/// "descriptionStrife" text there, its plain description before. The game caches keyword tooltips, so this one is built
/// each time instead.
/// </summary>
[HarmonyPatch(typeof(HoverTipFactory), nameof(HoverTipFactory.FromKeyword))]
public static class EmeraldPowerKeywordTipPatch
{
    [HarmonyPrefix]
    public static bool Prefix(CardKeyword keyword, ref IHoverTip __result)
    {
        if (keyword != DreamersKeywords.EmeraldPower) return true;
        var prefix = StringHelper.Slugify(keyword.ToString());
        var inStrife = StrifeAct.IsStrife(StrifeRun.State);
        __result = new HoverTip(new LocString("card_keywords", prefix + ".title"),
            new LocString("card_keywords", prefix + (inStrife ? ".descriptionStrife" : ".description")));
        return false;
    }
}
