using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Act 4's first node, shown on the map as a shadowed Grey "Chaos Emeralds" relic.
/// Fully heals the player (Ascension doesn't reduce it, unlike other Ancients), then offers 3 choices
/// (<see cref="StrifeShrineOption"/>): 50 Rings at the start of the next fight, an upgraded Rare card, or a Rare relic and
/// Rare potions. "Seven Miraculous Gems"; one random line per visit.
/// </summary>
public class StrifeShrine : CustomAncientModel
{
    private static readonly string IconPath = "emeralds/emerald_combo_grey.png".RelicImagePath();
    private static readonly string OutlinePath = "emeralds/emerald_combo_white.png".RelicImagePath();

    /// <summary>The "shadow" tint of the emerald (map icon and scene).</summary>
    public static readonly Color ShadowTint = new(0.13f, 0.12f, 0.17f);

    private static IReadOnlyList<RelicModel> Options =>
    [
        ModelDb.Relic<BundleOfRings>(),
        ModelDb.Relic<GiftFromTheChaoGarden>(),
        ModelDb.Relic<CommandersStash>(),
    ];

    protected override OptionPools MakeOptionPools => new(MakePool(Options.ToArray()));

    public override bool IsValidForAct(ActModel act) => StrifeAct.IsStrife(act);

    public override string? CustomScenePath => Path.Join(MainFile.ResPath, "scenes", "ancients", "strife_shrine.tscn");
    public override string? CustomMapIconPath => IconPath;
    public override string? CustomMapIconOutlinePath => OutlinePath;
    public override string? CustomRunHistoryIconPath => IconPath;
    public override string? CustomRunHistoryIconOutlinePath => OutlinePath;

    public override Color DialogueColor => new("2b2838");
    public override Color ButtonColor => new(0.08f, 0.07f, 0.1f, 0.6f);

    /// <summary>
    /// One random line every visit (no first-visit dialogue): a narration line for most characters (talk.ANY), or a line
    /// of their own for Shion and Seels (who never get the narration ones: <see cref="AnyCharacterDialogueBlacklist"/>).
    /// "You come to your senses..." is in the ANY pool twice: half the time it's that one, otherwise one of the two
    /// "revived" lines. (talk.firstVisitEver exists for the loc check but is never used.)
    /// </summary>
    protected override AncientDialogueSet DefineDialogues()
    {
        var set = base.DefineDialogues();
        return new AncientDialogueSet
        {
            FirstVisitEverDialogue = null,
            CharacterDialogues = set.CharacterDialogues,
            AgnosticDialogues = set.AgnosticDialogues,
        };
    }

    public override IEnumerable<CharacterModel> AnyCharacterDialogueBlacklist =>
    [
        ModelDb.Character<Character.ShionTheBruiser>(),
        ModelDb.Character<Character.SeelsTheReckless>(),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        Options.Select(relic => ShrineOption(relic.ToMutable())).ToList();

#if STS2_BETA
    private EventOption ShrineOption(RelicModel relic) => RelicOption(relic, async () =>
    {
        await RelicCmd.Obtain(relic, Owner!);
        Done();
    }, "INITIAL");
#else
    private EventOption ShrineOption(RelicModel relic) => RelicOption(relic, "INITIAL", null);
#endif

    protected override async Task BeforeEventStarted(bool isPreFinished)
    {
        // Not base: other Ancients heal less with Weary Traveler (Ascension), this one always heals to full
        if (isPreFinished) return;
        var creature = Owner!.Creature;
        await CreatureCmd.Heal(creature, creature.MaxHp - creature.CurrentHp, playAnim: false);
    }
}

/// <summary>The shrine's map node is the Grey Chaos Emeralds icon, darkened into a silhouette. Visual only.</summary>
[HarmonyPatch(typeof(NAncientMapPoint), nameof(NAncientMapPoint._Ready))]
public static class StrifeShrineMapIconPatch
{
    private static readonly AccessTools.FieldRef<NAncientMapPoint, TextureRect> IconRef =
        AccessTools.FieldRefAccess<NAncientMapPoint, TextureRect>("_icon");

    [HarmonyPostfix]
    public static void Postfix(NAncientMapPoint __instance)
    {
        var runState = MegaCrit.Sts2.Core.Runs.RunManager.Instance.DebugOnlyGetState();
        if (runState == null || !StrifeAct.IsStrife(runState)) return;
        var icon = IconRef(__instance);
        if (icon != null && GodotObject.IsInstanceValid(icon)) icon.SelfModulate = StrifeShrine.ShadowTint;
    }
}
