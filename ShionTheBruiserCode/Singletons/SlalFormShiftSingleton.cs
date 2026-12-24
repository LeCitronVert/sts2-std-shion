using System.Reflection;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Singletons;

/// <summary>
/// When Slal plays a Form (any Form: his own and the base game's, see <see cref="SlalMechanicsHelper.IsFormPower"/>),
/// he shapeshifts first (<see cref="SlalVfx.PlayFormShift"/>): he spins, turns white and morphs into the icon of the
/// Form's power, which gets its colors back for a moment, then everything plays backwards.
/// The card only resolves once he's spinning back (<see cref="SlalVfx.FormShiftResolveTime"/>): its power, its extras
/// (Anglerfish Form's Slippery) and what playing it triggers (Novel's Random) all come after the show.
/// So the Form's power is found ahead of time, from the card's code (<see cref="FindFormPower"/>).
/// The power is then applied silently (<see cref="SlalSilentFormPatch"/>): the animation already showed it.
/// Visual only: every client plays it on its own, nothing here touches the game state.
/// </summary>
public class SlalFormShiftSingleton() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>The power each Form card puts on its owner (null if none found), by card type.</summary>
    private static readonly Dictionary<Type, PowerModel?> FormPowers = new();

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        await base.BeforeCardPlayed(cardPlay);
        var card = cardPlay.Card;
        if (!IsSlalForm(card)) return;
        // The Form does nothing then
        if (Relics.FailedGoof.Replacing(card) != null) return;
        // Water's copies: Slal is already spinning through their icons (EmeraldPowerWater), no long shapeshift each
        if (EmeraldPowerWater.IsPlayingCopies(card.Owner)) return;

        if (SlalVfx.PlayFormShift(card.Owner.Creature, FindFormPower(card)?.BigIcon))
        {
            await Cmd.CustomScaledWait(0.8f, SlalVfx.FormShiftResolveTime);
        }
    }

    /// <summary>
    /// The power a Form card applies: read from the <c>PowerCmd.Apply&lt;T&gt;</c> calls in its <c>OnPlay</c>, preferring
    /// one named like a Form (Anglerfish Form applies Slippery too). Falls back on its <c>PowerVar&lt;T&gt;</c>s.
    /// Works for any card, the base game's included (Demon Form → Demon Form Power). Found once per card type.
    /// </summary>
    internal static PowerModel? FindFormPower(CardModel card)
    {
        var type = card.GetType();
        if (FormPowers.TryGetValue(type, out var known)) return known;

        PowerModel? found = null;
        try
        {
            found = Pick(AppliedPowerTypes(type))
                    ?? Pick(card.DynamicVars.Values.Select(PowerVarType).OfType<Type>());
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Couldn't find the Form power of {type.Name}: {e.Message}");
        }
        FormPowers[type] = found;
        return found;
    }

    private static PowerModel? Pick(IEnumerable<Type> powerTypes)
    {
        var types = powerTypes.Distinct().ToList();
        var type = types.FirstOrDefault(t => t.Name.Contains("Form", StringComparison.OrdinalIgnoreCase))
                   ?? types.FirstOrDefault();
        return type == null ? null : ModelDb.GetByIdOrNull<PowerModel>(ModelDb.GetId(type));
    }

    private static Type? PowerVarType(DynamicVar dynamicVar)
    {
        var type = dynamicVar.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PowerVar<>)
            ? type.GetGenericArguments()[0]
            : null;
    }

    /// <summary>
    /// The T of every <c>PowerCmd.Apply&lt;T&gt;</c> call in the card's <c>OnPlay</c> (the closest override), found by
    /// reading its IL. OnPlay is async: its body is its state machine's MoveNext.
    /// </summary>
    private static IEnumerable<Type> AppliedPowerTypes(Type cardType)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (var type = cardType; type != null && type != typeof(CardModel); type = type.BaseType)
        {
            var onPlay = type.GetMethod("OnPlay", flags);
            if (onPlay == null) continue;
            var stateMachine = onPlay.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
            MethodBase? body = stateMachine != null ? stateMachine.GetMethod("MoveNext", flags) : onPlay;
            return body == null ? [] : CalledApplyTypes(body);
        }
        return [];
    }

    private static List<Type> CalledApplyTypes(MethodBase method)
    {
        var found = new List<Type>();
        var il = method.GetMethodBody()?.GetILAsByteArray();
        if (il == null) return found;
        // call (0x28) and callvirt (0x6F) take a 4-byte method token. Other bytes can look like them: whatever doesn't
        // resolve to a PowerCmd.Apply<T> is skipped.
        for (var i = 0; i + 4 < il.Length; i++)
        {
            if (il[i] != 0x28 && il[i] != 0x6F) continue;
            MethodBase? called;
            try
            {
                called = method.Module.ResolveMethod(BitConverter.ToInt32(il, i + 1));
            }
            catch (Exception)
            {
                continue;
            }
            if (called is MethodInfo { IsGenericMethod: true, Name: nameof(PowerCmd.Apply) } apply
                && apply.DeclaringType == typeof(PowerCmd)
                && apply.GetGenericArguments() is [var powerType]
                && !powerType.ContainsGenericParameters
                && typeof(PowerModel).IsAssignableFrom(powerType))
            {
                found.Add(powerType);
                i += 4;
            }
        }
        return found;
    }

    internal static bool IsSlalForm(CardModel card) =>
        card.Owner?.Character is SlalTheEndless && SlalMechanicsHelper.IsFormPower(card);

    /// <summary>The Form's own power (Gorilla Form, Demon Form Power...), rather than its extras (Anglerfish Form's Slippery).</summary>
    internal static bool IsFormNamed(PowerModel power) =>
        power.Id.Entry.Contains("FORM", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// When Slal plays a Form, the Form's power is applied silently (no flash on him or in his power bar),
/// since <see cref="SlalFormShiftSingleton"/>'s animation showed it already. Other characters' Forms still flash,
/// and so do the extras a Form gives (Anglerfish Form's Slippery).
/// Both entry points: a Form Slal already has stacks through ModifyAmount, which Apply calls without its silent flag.
/// Visual only: <c>silent</c> just tells the UI not to flash.
/// </summary>
[HarmonyPatch]
public static class SlalSilentFormPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Apply),
        [typeof(PlayerChoiceContext), typeof(PowerModel), typeof(Creature), typeof(decimal), typeof(Creature), typeof(CardModel), typeof(bool)])]
    public static void Apply(PowerModel power, Creature target, CardModel? cardSource, ref bool silent)
    {
        if (ShouldSilence(power, target, cardSource)) silent = true;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.ModifyAmount))]
    public static void ModifyAmount(PowerModel power, CardModel? cardSource, ref bool silent)
    {
        if (ShouldSilence(power, power.Owner, cardSource)) silent = true;
    }

    private static bool ShouldSilence(PowerModel power, Creature? target, CardModel? cardSource) =>
        cardSource != null
        && SlalFormShiftSingleton.IsSlalForm(cardSource)
        && target == cardSource.Owner.Creature
        && SlalFormShiftSingleton.IsFormNamed(power);
}
