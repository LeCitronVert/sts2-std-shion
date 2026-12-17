using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// ALL Attacks hit a number of times equal to the energy paid for them + X, and gain Erratic when played.
/// <para>
/// "Energy paid" is what the play actually spent: X for X-cost cards, 0 for free or autoplayed cards.
/// The hit count of every attack command the card makes is overwritten (Twin Strike played for 1 hits 2 times,
/// not 4). Damage that isn't an attack command (HP loss, thorns...) isn't affected.
/// While the power is active, Attacks in your Hand show how many times they would hit, in their own text and on an extra
/// line (<see cref="DescriptionPatch"/>).
/// </para>
/// </summary>
public class UntelegraphAttacks : SeelsTheRecklessPower
{
    private class Data
    {
        /// <summary>Energy paid by each Attack currently being played.</summary>
        public readonly Dictionary<CardModel, int> energyPaid = [];
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(SeelsCardKeywords.Erratic)];

    protected override object InitInternalData() => new Data();

    private bool IsOwnAttack(CardModel card) => card.Type == CardType.Attack && card.Owner?.Creature == Owner;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (IsOwnAttack(cardPlay.Card))
        {
            GetInternalData<Data>().energyPaid[cardPlay.Card] = cardPlay.Resources.EnergySpent;
        }
        return Task.CompletedTask;
    }

    public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
    {
        if (attack.ModelSource is not CardModel card || attack.Attacker != Owner) return hitCount;
        return GetInternalData<Data>().energyPaid.TryGetValue(card, out var paid) ? paid + Amount : hitCount;
    }

    /// <summary>
    /// For cards that compute their own hit count (Pinball Move...): the number of times the card being played really hits,
    /// <paramref name="ownHits"/> unless its owner has this power. Without it, they'd skip their attack at 0.
    /// </summary>
    public static int ActualHits(CardModel card, int ownHits) =>
        card.Owner.Creature.GetPower<UntelegraphAttacks>() is { } power
        && power.GetInternalData<Data>().energyPaid.TryGetValue(card, out var paid) ? paid + power.Amount : ownHits;

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsOwnAttack(cardPlay.Card)) return Task.CompletedTask;

        if (cardPlay.PlayIndex == cardPlay.PlayCount - 1)
        {
            GetInternalData<Data>().energyPaid.Remove(cardPlay.Card);
        }
        if (!SeelsMechanicsHelper.IsErratic(cardPlay.Card))
        {
            Flash();
            SeelsMechanicsHelper.AddErratic(cardPlay.Card);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Hits an Attack in the Hand would get if played now (null if the power doesn't affect it).
    /// Pure: used by the card text.
    /// </summary>
    private static int? PreviewHitCount(CardModel card)
    {
        if (card.Type != CardType.Attack || card.CombatState is null || card.Pile?.Type != PileType.Hand) return null;
        // Played by its first player, a Team-Up doesn't attack: the partner's copy does
        if (card is TeamUpCard { Initiator: null }) return null;
        var amount = card.Owner?.Creature.GetPowerAmount<UntelegraphAttacks>() ?? 0;
        if (amount <= 0) return null;

        var paid = card.EnergyCost.CostsX
            ? card.Owner!.PlayerCombatState?.Energy ?? 0
            : Math.Max(0, card.EnergyCost.GetResolved());
        return paid + amount;
    }

    /// <summary>The names a card's own hit count can have in its text. Only the first one found is it.</summary>
    private static readonly string[] HitCountVars = ["CalculatedHits", "HitAmount", "HitCount", "Hits", "Repeat"];

    /// <summary>The number in the card's text that says how many times it hits, if it has one.</summary>
    private static DynamicVar? FindHitCountVar(CardModel card)
    {
        // "Your X" there, the partner's X is added to it
        if (card is SeelsBlowoutBlast or DoubleBoost { IsPartnerCopy: false }) return null;
        // Repeat is something else there (cards copied, orbs channeled)
        var names = card is HeirloomHammer or IceLance ? HitCountVars.Where(n => n != "Repeat") : HitCountVars;
        foreach (var name in names)
        {
            if (card.DynamicVars.TryGetValue(name, out var hits)) return hits;
        }
        return null;
    }

    /// <summary>
    /// Attacks in your Hand: their own hit count ("3 times", "(Hits 5 times)") shows the hits they'd really get, and
    /// "Untelegraph Attacks: hits N times." is added for those that don't say it.
    /// </summary>
    [HarmonyPatch]
    public static class DescriptionPatch
    {
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.GetDeclaredMethods(typeof(CardModel))
                .First(m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);

        // Only the shown value, only while the text is written
        [HarmonyPrefix]
        public static void Prefix(CardModel __instance, PileType pileType, out (DynamicVar Var, decimal Shown)? __state)
        {
            __state = null;
            if (pileType != PileType.Hand || PreviewHitCount(__instance) is not { } hits) return;
            if (FindHitCountVar(__instance) is not { } hitCount) return;
            __state = (hitCount, hitCount.PreviewValue);
            hitCount.PreviewValue = hits;
        }

        [HarmonyFinalizer]
        public static void Finalizer((DynamicVar Var, decimal Shown)? __state)
        {
            if (__state is { } state) state.Var.PreviewValue = state.Shown;
        }

        [HarmonyPostfix]
        public static void Postfix(CardModel __instance, PileType pileType, ref string __result)
        {
            if (pileType != PileType.Hand) return;
            if (PreviewHitCount(__instance) is not { } hits) return;

            var line = new LocString("powers", "SHIONTHEBRUISER-UNTELEGRAPH_ATTACKS.cardText");
            line.Add("Amount", hits);
            __result += "\n" + line.GetFormattedText();
        }
    }
}
