using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Encounters;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// The Trial (vanilla): the Author's trial, a 5th defendant (1 in 5, rolled in <see cref="NinjaTrialPatch"/>).
/// A procuror (Trixie) argues against an absent man. Three stages:
/// - DECIDE: Guilty: gain 3 / 5 / 8 Max HP, the trial ends.
/// - OBJECT (stages 1-2): downgrade a random upgraded card (named in the option), the trial goes on.
/// - DECIDE: Innocent (stage 3): fight the Procuror (<see cref="ProcurorEncounter"/>). Win: normal rewards and Whimsical Hat.
/// The event picks up again after the fight (won or Cornered).
///
/// Multiplayer: the Trial isn't shared (each player has their own, with their own defendant roll), but an event fight
/// takes every player. So the Author is rolled from a run-wide seed (same floor = same roll for everyone), and when a
/// player chooses to fight, every player whose Trial is over is pulled in; anyone still deciding joins the moment
/// they're done. The fight starts once everyone is in.
/// Text: localization/*/events.json, "TRIAL.pages.AUTHOR*" keys.
/// </summary>
public static class AuthorTrial
{
    private const int Odds = 5;
    private static readonly int[] GuiltyMaxHp = [3, 5, 8];

    /// <summary>Placeholder: the Trixie sprite on the stand (MISSING_IMAGES.tsv: "Trixie's Trial").</summary>
    public static string ProcurorPath => "events/author_trial.png".ImagePath();
    private static string TrialStartedPath => ImageHelper.GetImagePath("events/trial_started.png");

    private static readonly MethodInfo L10NLookupMethod = AccessTools.Method(typeof(EventModel), "L10NLookup");
    private static readonly MethodInfo SetEventStateMethod = AccessTools.Method(typeof(EventModel), "SetEventState");
    private static readonly MethodInfo SetTrialFinishedMethod = AccessTools.Method(typeof(Trial), "SetTrialFinished");
    private static readonly FieldInfo CombatSynchronizerField = AccessTools.Field(typeof(EventModel), "_combatSynchronizer");
    private static readonly FieldInfo EnteringEventCombatField = AccessTools.Field(typeof(EventModel), "EnteringEventCombat");
    private static readonly MethodInfo NodeSetter = AccessTools.PropertySetter(typeof(EventModel), nameof(EventModel.Node));

    /// <summary>Who's in the fight, for one event room (keyed by its first player's event instance).</summary>
    private sealed class FightState
    {
        public bool pending;
        public readonly HashSet<Player> ready = [];
    }

    private static readonly ConditionalWeakTable<EventModel, FightState> Fights = new();

    /// <summary>Same result for every player of the run on this floor.</summary>
    public static bool Rolls(Trial trial)
    {
        var runState = trial.Owner!.RunState;
        var rng = new Rng(runState.Rng.Seed + (ulong)runState.TotalFloor, "SHIONTHEBRUISER-AUTHOR_TRIAL");
        return rng.NextInt(Odds) == 0;
    }

    private static LocString L10NLookup(EventModel trial, string key) => (LocString)L10NLookupMethod.Invoke(trial, [key])!;

    private static void SetEventState(Trial trial, LocString description, EventOption[] options) =>
        SetEventStateMethod.Invoke(trial, [description, options]);

    private static void SetTrialFinished(Trial trial, string key) => SetTrialFinishedMethod.Invoke(trial, [key]);

    public static void Start(Trial trial)
    {
        var room = NEventRoom.Instance;
        if (LocalContext.IsMe(trial.Owner) && room?.Layout is { } layout)
        {
            layout.RemoveNodesOnPortrait();
            layout.AddVfxAnchoredToPortrait(CreateProcuror());
            room.SetPortrait(PreloadManager.Cache.GetTexture2D(TrialStartedPath));
        }
        Stage(trial, 0);
    }

    /// <summary>Same spot as the Ninja (vanilla's defendant position), scaled for the Trixie sprite.</summary>
    private static Node2D CreateProcuror()
    {
        var root = new Node2D { Position = new Vector2(292f, 68f), Scale = new Vector2(1.04f, 1.04f) };
        root.AddChild(new Sprite2D
        {
            Texture = PreloadManager.Cache.GetTexture2D(ProcurorPath),
            Position = new Vector2(568f, 640f),
            Scale = new Vector2(0.75f, 0.75f), //todo : choose value
        });
        return root;
    }

    private static readonly string[] StagePages = ["AUTHOR", "AUTHOR_OBJECT_1", "AUTHOR_OBJECT_2"];

    private static void Stage(Trial trial, int stage)
    {
        var maxHp = GuiltyMaxHp[stage];
        var guiltyDescription = L10NLookup(trial, "TRIAL.pages.AUTHOR.options.GUILTY.description");
        guiltyDescription.Add(new DynamicVar("MaxHp", maxHp));
        var guilty = new EventOption(trial, () => Guilty(trial, maxHp),
            L10NLookup(trial, "TRIAL.pages.AUTHOR.options.GUILTY.title"), guiltyDescription,
            "TRIAL.pages.AUTHOR.options.GUILTY", []).ThatHasDynamicTitle();

        EventOption second;
        if (stage < StagePages.Length - 1)
        {
            // The card is picked now so the option can name it (event Rng: same pick on every client)
            var upgraded = PileType.Deck.GetPile(trial.Owner!).Cards.Where(c => c.IsUpgraded).ToList();
            var card = upgraded.Count > 0 ? trial.Rng.NextItem(upgraded) : null;
            var objectDescription = L10NLookup(trial, "TRIAL.pages.AUTHOR.options.OBJECT.description");
            objectDescription.Add(new StringVar("Card",
                card?.Title ?? L10NLookup(trial, "TRIAL.pages.AUTHOR.noCard").GetFormattedText()));
            second = new EventOption(trial, () => Object(trial, stage, card),
                L10NLookup(trial, "TRIAL.pages.AUTHOR.options.OBJECT.title"), objectDescription,
                "TRIAL.pages.AUTHOR.options.OBJECT", card == null ? [] : [HoverTipFactory.FromCard(card)]).ThatHasDynamicTitle();
        }
        else
        {
            second = new EventOption(trial, () => Innocent(trial), "TRIAL.pages.AUTHOR.options.INNOCENT");
        }

        var description = L10NLookup(trial, "TRIAL.trialFormat");
        description.Add(new StringVar("TrialStory", L10NLookup(trial, $"TRIAL.pages.{StagePages[stage]}.description").GetRawText()));
        SetEventState(trial, description, [guilty, second]);
    }

    private static async Task Guilty(Trial trial, int maxHp)
    {
        await CreatureCmd.GainMaxHp(trial.Owner!.Creature, maxHp);
        SetTrialFinished(trial, "TRIAL.pages.AUTHOR_GUILTY.description");
    }

    private static Task Object(Trial trial, int stage, CardModel? card)
    {
        if (card != null && card.IsUpgraded)
        {
            CardCmd.Downgrade(card);
            CardCmd.Preview(card, 2f, CardPreviewStyle.EventLayout);
        }
        Stage(trial, stage + 1);
        return Task.CompletedTask;
    }

    private static Task Innocent(Trial trial)
    {
        SetEventState(trial, L10NLookup(trial, "TRIAL.pages.AUTHOR_INNOCENT.description"),
            [new EventOption(trial, () => Fight(trial), "TRIAL.pages.AUTHOR_INNOCENT.options.FIGHT")]);
        return Task.CompletedTask;
    }

    private static Task Fight(Trial trial)
    {
        if (Session() is not { } session) return Task.CompletedTask;
        var state = Fights.GetOrCreateValue(session);
        state.pending = true;

        Join(trial, state);
        foreach (var other in RunManager.Instance.EventSynchronizer.Events)
        {
            if (other != trial && other.IsFinished) Join(other, state);
        }
        return Task.CompletedTask;
    }

    private static EventModel? Session() => RunManager.Instance.EventSynchronizer.Events.FirstOrDefault();

    /// <summary>A player is in: same steps as EventModel.EnterCombatWithoutExitingEvent (which refuses unshared events).</summary>
    private static void Join(EventModel eventModel, FightState state)
    {
        if (eventModel.Owner is not { } player || !state.ready.Add(player)) return;
        if (CombatSynchronizerField.GetValue(eventModel) is not EventCombatSynchronizer synchronizer) return;

        (EnteringEventCombatField.GetValue(eventModel) as Action)?.Invoke();
        if (LocalContext.IsMe(player)) NodeSetter.Invoke(eventModel, [null]);

        IReadOnlyList<Reward> rewards = [new RelicReward(ModelDb.Relic<WhimsicalHat>().ToMutable(), player)];
        synchronizer.ReadyToEnterCombat(ModelDb.Encounter<ProcurorEncounter>(), player, rewards, shouldResumeAfterCombat: true);
    }

    /// <summary>A player's event just ended: if someone is waiting to fight, they're pulled in.</summary>
    internal static void AfterEventFinished(EventModel eventModel)
    {
        if (Session() is not { } session || !Fights.TryGetValue(session, out var state) || !state.pending) return;
        Join(eventModel, state);
    }

    /// <summary>Back from the fight: the trial's last page.</summary>
    internal static bool TryResume(EventModel eventModel, AbstractRoom exitedRoom)
    {
        if (eventModel is not Trial trial || exitedRoom is not CombatRoom { Encounter: ProcurorEncounter encounter }) return false;

        if (Session() is { } session && Fights.TryGetValue(session, out var state)) state.pending = false;
        if (!trial.IsFinished)
        {
            SetTrialFinished(trial, encounter.Cornered ? "TRIAL.pages.AUTHOR_CORNERED.description" : "TRIAL.pages.AUTHOR_WON.description");
        }
        return true;
    }
}

[HarmonyPatch(typeof(EventModel), "SetEventFinished")]
public static class AuthorTrialFinishedPatch
{
    [HarmonyPostfix]
    public static void Postfix(EventModel __instance) => AuthorTrial.AfterEventFinished(__instance);
}

[HarmonyPatch(typeof(EventModel), nameof(EventModel.Resume))]
public static class AuthorTrialResumePatch
{
    [HarmonyPrefix]
    public static bool Prefix(EventModel __instance, AbstractRoom exitedRoom, ref Task __result)
    {
        if (!AuthorTrial.TryResume(__instance, exitedRoom)) return true;
        __result = Task.CompletedTask;
        return false;
    }
}

/// <summary>Preloads the procuror's picture with the Trial's other assets.</summary>
[HarmonyPatch(typeof(Trial), nameof(Trial.GetAssetPaths))]
public static class AuthorTrialAssetsPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref IEnumerable<string> __result)
    {
        __result = [..__result, AuthorTrial.ProcurorPath];
    }
}
