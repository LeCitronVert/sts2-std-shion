using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Chaos Lesson. Shadow warns you about the Chaos Emerald you hold. Any act, once every player has at least one of them,
/// however they got it. Not shared: each player makes their own choice.
/// - Reassure him: gain Torn Journal.
/// - Ignore his warning: gain Broken Inhibitor.
/// - Reflect on your past mistakes (Dreamers only): a relic of their own. Shion: Learned Lesson, Slal: Failed Goof,
///   Seels: Second Banana, Fry: Crushed Earpiece.
/// </summary>
public sealed class ChaosLesson : DreamersEventModel
{
    public override bool IsAllowed(IRunState runState) =>
        runState.Players.All(player => ChaosEmeraldHelper.HeldColors(player).Count > 0);

    /// <summary>The Dreamer's own relic and the key of their page. Null for another character.</summary>
    private static (RelicModel Relic, string Key)? OwnLesson(Player? player) => player?.Character switch
    {
        Character.ShionTheBruiser => (ModelDb.Relic<LearnedLesson>(), "SHION"),
        SlalTheEndless => (ModelDb.Relic<FailedGoof>(), "SLAL"),
        SeelsTheReckless => (ModelDb.Relic<SecondBanana>(), "SEELS"),
        FryTheCommander => (ModelDb.Relic<CrushedEarpiece>(), "FRY"),
        _ => null,
    };

    /// <summary>The Dreamers know him: PAGE_DREAMER for them, PAGE for the others.</summary>
    private LocString Page(string page) =>
        L10NLookup($"{Id.Entry}.pages.{page}{(OwnLesson(Owner) != null ? "_DREAMER" : "")}.description");

    public override LocString InitialDescription => Page("INITIAL");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        List<EventOption> options =
        [
            new(this, () => Gain(ModelDb.Relic<TornJournal>(), Page("REASSURE")), $"{Id.Entry}.pages.INITIAL.options.REASSURE",
                HoverTipFactory.FromRelic<TornJournal>()),
            new(this, () => Gain(ModelDb.Relic<BrokenInhibitor>(), Page("IGNORE")), $"{Id.Entry}.pages.INITIAL.options.IGNORE",
                HoverTipFactory.FromRelic<BrokenInhibitor>()),
        ];
        if (OwnLesson(Owner) is { } own)
        {
            options.Add(new EventOption(this,
                () => Gain(own.Relic, L10NLookup($"{Id.Entry}.pages.REFLECT_{own.Key}.description")),
                $"{Id.Entry}.pages.INITIAL.options.REFLECT_{own.Key}", HoverTipFactory.FromRelic(own.Relic)));
        }
        return options;
    }

    private async Task Gain(RelicModel relic, LocString result)
    {
        await RelicCmd.Obtain(relic.ToMutable(), Owner!);
        SetEventFinished(result);
    }
}
