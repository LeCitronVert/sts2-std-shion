using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;

namespace ShionTheBruiser.ShionTheBruiserCode.Encounters;

/// <summary>
/// Shadow Abby, fought from Shadow Resurgence ("Try and exhaust her", Events/ShadowResurgence.cs). Never in an act's
/// encounter pool. Like the Battleworn Dummy, no regular rewards: the event hands out its own once it resumes.
/// </summary>
public sealed class ShadowAbbyEncounter() : CustomEncounterModel(RoomType.Monster)
{
    private const string RescuedKey = "Rescued";

    private bool _rescued;

    /// <summary>Set by Shadow Abby after her third attack.</summary>
    public bool Rescued
    {
        get => _rescued;
        set
        {
            AssertMutable();
            _rescued = value;
        }
    }

    public override bool ShouldGiveRewards => false;

    public override bool IsValidForAct(ActModel act) => false;

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ShadowAbby>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ShadowAbby>().ToMutable(), null)];

    public override Dictionary<string, string> SaveCustomState() => new() { [RescuedKey] = Rescued.ToString() };

    public override void LoadCustomState(Dictionary<string, string> state)
    {
        if (state.TryGetValue(RescuedKey, out var rescued)) Rescued = bool.Parse(rescued);
    }
}

/// <summary>
/// Game over text when Shadow Abby wins: "A critical hit! The wild {className} fainted!", {className} being the
/// character's title without its leading "The" (The Bruiser: Bruiser, The Ironclad: Ironclad).
/// </summary>
[HarmonyLib.HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.GetLossMessageFor))]
public static class ShadowAbbyLossMessagePatch
{
    private const string Article = "The ";

    [HarmonyLib.HarmonyPostfix]
    public static void Postfix(EncounterModel __instance, CharacterModel character, MegaCrit.Sts2.Core.Localization.LocString __result)
    {
        if (__instance is not ShadowAbbyEncounter) return;
        var title = character.Title.GetFormattedText().Trim();
        if (title.StartsWith(Article, StringComparison.OrdinalIgnoreCase)) title = title[Article.Length..].TrimStart();
        __result.Add("className", title);
    }
}
