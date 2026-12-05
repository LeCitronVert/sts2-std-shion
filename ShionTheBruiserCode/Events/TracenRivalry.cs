using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Relics;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Tracen Rivalry. Gentildonna checks on Shion's progress (other characters: "some kind of weird horse freak").
/// Appears once someone in the run cleared Ascension 2 with Shion (<see cref="ShionProgress"/>), in Act 1 or 2, or in
/// Act 3 when every player holds Unity. Not shared: each player picks their own challenge for the next Boss fight
/// (Your Power, Your Guts, Your Wit; multiplayer versions compare teammates), tracked by a hidden
/// <see cref="GentildonnasChallenge"/> relic. Fulfilled: Generous Rewards from that fight.
/// </summary>
public sealed class TracenRivalry : DreamersEventModel
{
    private const int RequiredAscensionCleared = 2;
    private const int LastActIndexWithoutUnity = 1;
    private const int LastActIndex = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("PowerSolo", GentildonnasChallenge.PowerSoloPercent),
        new DynamicVar("PowerMulti", GentildonnasChallenge.PowerMultiPercent),
        new DynamicVar("GutsSolo", GentildonnasChallenge.GutsSoloPercent),
        new DynamicVar("WitSolo", GentildonnasChallenge.WitSoloGoal[0]),
        new GoldVar(GentildonnasChallenge.GenerousGold),
    ];

    public override bool IsAllowed(IRunState runState)
    {
        var act = runState.CurrentActIndex;
        var actAllowed = act <= LastActIndexWithoutUnity
                         || (act == LastActIndex && runState.Players.All(StrifeRun.HoldsUnity));
        return actAllowed
               && ShionProgress.HasClearedAscension(runState, RequiredAscensionCleared)
               && !runState.Players.Any(p => p.Relics.Any(r => r is GentildonnasChallenge));
    }

    public override void CalculateVars()
    {
        if (Owner != null) DynamicVars["WitSolo"].BaseValue = GentildonnasChallenge.WitGoal(Owner.RunState);
    }

    public override LocString InitialDescription =>
        L10NLookup($"{Id.Entry}.pages.{(Owner?.Character is Character.ShionTheBruiser ? "INITIAL_SHION" : "INITIAL")}.description");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var suffix = Owner != null && Owner.RunState.Players.Count > 1 ? "_MP" : "";
        return
        [
            Option(GentildonnaChallengeKind.Power, $"POWER{suffix}"),
            Option(GentildonnaChallengeKind.Guts, $"GUTS{suffix}"),
            Option(GentildonnaChallengeKind.Wit, $"WIT{suffix}"),
        ];
    }

    private EventOption Option(GentildonnaChallengeKind kind, string key) =>
        new(this, () => Accept(kind), $"{Id.Entry}.pages.INITIAL.options.{key}", GenerousRewardsTip());

    private IHoverTip GenerousRewardsTip()
    {
        var description = L10NLookup($"{Id.Entry}.generousRewards.description");
        description.Add(new DynamicVar("Gold", GentildonnasChallenge.GenerousGold));
        return new HoverTip(L10NLookup($"{Id.Entry}.generousRewards.title"), description.GetFormattedText());
    }

    private async Task Accept(GentildonnaChallengeKind kind)
    {
        var relic = (GentildonnasChallenge)ModelDb.Relic<GentildonnasChallenge>().ToMutable();
        relic.Kind = (int)kind;
        await RelicCmd.Obtain(relic, Owner!);
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.CHOSEN.description"));
    }
}
