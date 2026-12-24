using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using BaseLib.Audio;
using ShionTheBruiser.ShionTheBruiserCode.Ancients;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>What a player told Cosmo at the end (it picks their victory message).</summary>
public enum CosmoEndingChoice
{
    /// <summary>"Go back to the Spire."</summary>
    Aggressive,
    /// <summary>"Move on."</summary>
    Pacific,
    /// <summary>Dreamers only: "Go home to Tails Dreamer."</summary>
    Home,
    /// <summary>"Hesitate."</summary>
    Neutral,
}

/// <summary>
/// The good ending (since 2026-12-08), after the Act 4 Architect falls: the screen goes white, then to a dream like the
/// Mystery Dungeon personality test (scenes/ancients/cosmo_ending.tscn), with "cosmo_ending.mp3". Cosmo talks to each
/// player in the ancient dialogue UI, then offers character-specific answers as ancient options: go back, hesitate, move on,
/// and go home for the Dreamers. She answers, then on Proceed the screen fades to white with a sound and the run's victory
/// screen follows, its message depending on the answer. Shorter, more ambiguous text since 2026-12-17 (Al's ending).
/// Not shared: in multiplayer everyone has their own talk; the victory waits for everyone (ActChangeSynchronizer).
/// An ancient only for its UI: never offered on a map (<see cref="IsValidForAct"/>), no relics.
/// </summary>
public sealed class CosmoEnding : CustomAncientModel
{
    public static readonly string Music = Path.Join(MainFile.ResPath, "audio", "music", "cosmo_ending.mp3");
    public static readonly string DisappearSfx = Path.Join(MainFile.ResPath, "audio", "sfx", "disappear.wav");

    private const float WhiteOutTime = 1.4f;

    /// <summary>Each player's answer (for the victory screen). Every client records every player's.</summary>
    private static readonly Dictionary<ulong, CosmoEndingChoice> Choices = new();

    public static CosmoEndingChoice? ChoiceOf(Player player) =>
        Choices.TryGetValue(player.NetId, out var choice) ? choice : null;

    public static void ResetForNewRun() => Choices.Clear();

    protected override OptionPools MakeOptionPools => new(MakePool(Array.Empty<RelicModel>()));

    public override bool IsValidForAct(ActModel act) => false;

    public override string? CustomScenePath => Path.Join(MainFile.ResPath, "scenes", "ancients", "cosmo_ending.tscn");
    public override string? CustomMapIconPath => "ancients/cosmo_map.png".ImagePath();
    public override string? CustomMapIconOutlinePath => "ancients/cosmo_map_outline.png".ImagePath();
    public override string? CustomRunHistoryIconPath => "ancients/cosmo_icon.png".ImagePath();
    public override string? CustomRunHistoryIconOutlinePath => "ancients/cosmo_icon_outline.png".ImagePath();

    // Same colors as Cosmo's welcome
    public override Color DialogueColor => new("3f6b2c");
    public override Color ButtonColor => new(0.22f, 0.12f, 0.04f, 0.5f);

    // No heal, no HP reset: the run is over
    protected override Task BeforeEventStarted(bool isPreFinished) => Task.CompletedTask;

    /// <summary>
    /// A placeholder line for the first visit and a repeatable one: the game needs a valid dialogue to pick. The real
    /// lines are built by <see cref="BuildDialogue"/> (<see cref="CosmoEndingDialoguePatch"/>).
    /// </summary>
    protected override AncientDialogueSet DefineDialogues() => new()
    {
        FirstVisitEverDialogue = new AncientDialogue(""),
        CharacterDialogues = new Dictionary<string, IReadOnlyList<AncientDialogue>>(),
        AgnosticDialogues = [new AncientDialogue("")],
    };

    // ── Who's talking ──────────────────────────────────────────────────────────

    /// <summary>The key of that player's lines, in all of Act 4: their character, Gunvolt or Copen for the duo, else OTHER.</summary>
    internal static string KeyOf(Player player) => player.Character switch
    {
        Ironclad => "IRONCLAD",
        Silent => "SILENT",
        Defect => "DEFECT",
        Regent => "REGENT",
        Necrobinder => "NECROBINDER",
        Character.ShionTheBruiser => "SHION",
        SlalTheEndless => "SLAL",
        SeelsTheReckless => "SEELS",
        FryTheCommander => "FRY",
        _ when player.Character.Id.Entry == FinishThisCards.FoolId => "FOOL",
        _ when player.Character.Id.Entry == FinishThisCards.GunvoltId =>
            GunvoltFinaleInterop.IsGunvoltTaggedIn(player) ? "GUNVOLT" : "COPEN",
        _ when player.Character.Id.Entry == EudenInterop.CharacterId => "EUDEN",
        _ when player.Character.Id.Entry == RanInterop.CharacterId => "RAN",
        _ => "OTHER",
    };

    private static bool IsDreamer(string key) => key is "SHION" or "SLAL" or "SEELS" or "FRY";

    /// <summary>Whether Cosmo (not Neow) welcomed the party at the start of this run.</summary>
    private static bool CosmoGreetedThisRun(Player player)
    {
        var acts = player.RunState.Acts;
        if (acts.Count == 0) return false;
        var rooms = CosmoAccess.Rooms(acts[0]);
        return rooms is { HasAncient: true } && rooms.Ancient is Cosmo;
    }

    // ── Dialogue ───────────────────────────────────────────────────────────────

    private LocString Loc(string key) => new(LocTable, $"{Id.Entry}.{key}");

    /// <summary>That character's line, or the OTHER one if they have none.</summary>
    private string KeyOrOther(string prefix, string key, string suffix = "") =>
        Loc($"{prefix}.{key}{suffix}").Exists() ? $"{prefix}.{key}" : $"{prefix}.OTHER";

    /// <summary>The local player already beat the Architect in an earlier run.</summary>
    private static bool HasWonBefore => StrifeScores.ArchitectWins > 1;

    /// <summary>
    /// Cosmo's greeting (with how many times it's been), her comment on the fight, the character's thoughts, their line,
    /// her answer. Local and cosmetic (chaotic RNG, this profile's wins), like the game's ancient dialogue.
    /// </summary>
    internal IReadOnlyList<AncientDialogueLine> BuildDialogue(Player owner)
    {
        var rng = Rng.Chaotic;
        var key = KeyOf(owner);
        List<(LocString Text, AncientDialogueSpeaker Speaker)> lines = [(Loc("lines.GREETING"), AncientDialogueSpeaker.Ancient)];

        if (HasWonBefore)
        {
            var again = Loc("lines.GREETING_AGAIN");
            again.Add("Times", Ordinal(StrifeScores.ArchitectWins));
            lines.Add((again, AncientDialogueSpeaker.Ancient));
        }

        var comments = FightComments(owner);
        if (comments.Count > 0) lines.Add((Loc($"lines.FIGHT.{rng.NextItem(comments)}"), AncientDialogueSpeaker.Ancient));

        var thought = IsDreamer(key) ? $"DREAMER.{rng.NextInt(3)}"
            : CosmoGreetedThisRun(owner) ? $"GREETED.{rng.NextInt(3)}"
            : "STRANGER";
        lines.Add((Loc($"lines.REACTION.{thought}"), AncientDialogueSpeaker.Character));
        lines.Add((Loc(KeyOrOther("lines.CHARACTER", key)), AncientDialogueSpeaker.Character));
        lines.Add((Loc($"lines.OVER.{rng.NextInt(2)}"), AncientDialogueSpeaker.Ancient));
        return ToDialogue(lines, "next.ANSWER");
    }

    /// <summary>The lines in order, each with a "next" button but the last one (the one before it says <paramref name="lastNext"/>).</summary>
    private IReadOnlyList<AncientDialogueLine> ToDialogue(IReadOnlyList<(LocString Text, AncientDialogueSpeaker Speaker)> lines, string lastNext) =>
        lines.Select((line, i) => new AncientDialogueLine("")
        {
            LineText = line.Text,
            Speaker = line.Speaker,
            NextButtonText = i == lines.Count - 1 ? null : Loc(i == lines.Count - 2 ? lastNext : "next.CONTINUE"),
        }).ToList();

    /// <summary>The comments that fit how the Architect fight went for that player (none after a reload).</summary>
    private static List<string> FightComments(Player player)
    {
        List<string> comments = [];
        if (StrifeFightRecord.Of(player) is not { } fight) return comments;
        if (fight.UsedNoEmerald) comments.Add("NO_EMERALD");
        if (fight.UsedAllEmeralds) comments.Add("ALL_EMERALDS");
        if (!fight.TookAttackDamage) comments.Add("UNHURT");
        if (fight.ReachedHalfHp) comments.Add("HALF_HP");
        return comments;
    }

    private static string Ordinal(int n) => n + ((n % 100) is >= 11 and <= 13 ? "th" : (n % 10) switch
    {
        1 => "st",
        2 => "nd",
        3 => "rd",
        _ => "th",
    });

    // ── Options ────────────────────────────────────────────────────────────────

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner!;
        var key = KeyOf(owner);
        List<EventOption> options =
        [
            Option(CosmoEndingChoice.Aggressive, key),
            Option(CosmoEndingChoice.Neutral, key),
            Option(CosmoEndingChoice.Pacific, key),
        ];
        if (IsDreamer(key))
        {
            // Shion: her usual line or her Berserk one, 50/50
            var home = key == "SHION" && Rng.NextBool() ? "SHION_BERSERK" : key;
            options.Add(Option(CosmoEndingChoice.Home, home));
        }
        return options;
    }

    private EventOption Option(CosmoEndingChoice choice, string key)
    {
        var group = $"options.{choice.ToString().ToUpperInvariant()}";
        var titleKey = KeyOrOther(group, key, ".title");
        return new EventOption(this, () => Choose(choice), Loc($"{titleKey}.title"), Loc($"{group}.description"), titleKey,
            Array.Empty<IHoverTip>());
    }

    /// <summary>Cosmo answers, then concludes; then only Proceed is left.</summary>
    private Task Choose(CosmoEndingChoice choice)
    {
        Choices[Owner!.NetId] = choice;
        List<LocString> answer = [..Answer(choice), Loc("lines.CONCLUSION")];
        Reaction = ToDialogue(answer.Select(l => (l, AncientDialogueSpeaker.Ancient)).ToList(), "next.CONTINUE");
        var proceed = new EventOption(this, Proceed, Loc("options.PROCEED.title"), Loc("options.PROCEED.description"),
            "PROCEED", Array.Empty<IHoverTip>());
        SetEventState(answer[0], [proceed]);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Her answer to that choice. Chaotic RNG, not the event's: the pool depends on this profile's wins, which differ
    /// between clients (the text is only shown to its player).
    /// </summary>
    private List<LocString> Answer(CosmoEndingChoice choice)
    {
        var rng = Rng.Chaotic;
        switch (choice)
        {
            case CosmoEndingChoice.Aggressive:
                // 3 = "Not ready for it to be over yet", 4 = the rarer "one more time": only after an earlier win
                int[] pool = HasWonBefore ? [0, 0, 1, 1, 2, 2, 3, 3, 4] : [0, 1, 2];
                return [Loc($"answers.AGGRESSIVE.{rng.NextItem(pool)}")];
            case CosmoEndingChoice.Neutral:
                return [Loc("answers.NEUTRAL.0"), Loc("answers.NEUTRAL.1")];
            case CosmoEndingChoice.Home:
                var home = Loc($"answers.HOME.{rng.NextInt(3)}");
                home.Add("Reflexive", Reflexive(Owner!.Character));
                return [home];
            default:
                return [Loc($"answers.PACIFIC.{rng.NextInt(2)}")];
        }
    }

    /// <summary>herself / himself / themselves.</summary>
    private static string Reflexive(CharacterModel character)
    {
        var pronoun = new LocString("characters", character.Id.Entry + ".pronounObject");
        return (pronoun.Exists() ? pronoun.GetRawText().Trim().ToLowerInvariant() : "") switch
        {
            "her" => "herself",
            "him" => "himself",
            "it" => "itself",
            _ => "themselves",
        };
    }

    /// <summary>
    /// Her answer to the player's choice and her conclusion. The ancient screen has no description box, so they're shown
    /// as more lines of hers once the options change (<see cref="CosmoEndingReactionPatch"/>).
    /// </summary>
    internal IReadOnlyList<AncientDialogueLine>? Reaction { get; private set; }

    /// <summary>White out with the "disappear" sound, then this player is ready: the victory comes once everyone is.</summary>
    private async Task Proceed()
    {
        if (Owner == null || !LocalContext.IsMe(Owner)) return;
        if (ResourceLoader.Exists(DisappearSfx)) new ModSound(DisappearSfx).Play();
        await StrifeWhiteout.FadeIn(WhiteOutTime);
        RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
    }

    /// <summary>The victory screen's line for that player's answer.</summary>
    public static string VictoryLine(Player player)
    {
        return EndingLine(player.Character, ChoiceOf(player) ?? CosmoEndingChoice.Pacific);
    }

    /// <summary>The ending line for that character and answer (victory screen, run history).</summary>
    public static string EndingLine(CharacterModel character, CosmoEndingChoice choice)
    {
        // Hesitating ends like moving on
        if (choice == CosmoEndingChoice.Neutral) choice = CosmoEndingChoice.Pacific;
        var line = new LocString(StrifeScores.Table, $"SHIONTHEBRUISER-STRIFE_VICTORY.ending.{choice.ToString().ToUpperInvariant()}");
        line.Add("ClassName", StrifeDialogueEvent.ClassName(character));
        line.Add("FirstName", character.TitleObject.GetFormattedText());
        // Characters going by "they" take a plural verb ("Seels are off to new horizons")
        // (the loc key directly: the beta branch has no CharacterModel.PronounSubject)
        var pronoun = new LocString("characters", character.Id.Entry + ".pronounSubject");
        var plural = pronoun.Exists() && string.Equals(pronoun.GetRawText().Trim(), "they", StringComparison.OrdinalIgnoreCase);
        line.Add("Be", plural ? "are" : "is");
        return line.GetFormattedText();
    }
}

/// <summary>The ending's dialogue is built by <see cref="CosmoEnding.BuildDialogue"/>, not picked from visit counts.</summary>
[HarmonyPatch(typeof(NAncientEventLayout), nameof(NAncientEventLayout.SetDialogue))]
public static class CosmoEndingDialoguePatch
{
    [HarmonyPrefix]
    public static void Prefix(NAncientEventLayout __instance, ref IReadOnlyList<AncientDialogueLine> lines)
    {
        if (CosmoAccess.AncientEvent(__instance) is not CosmoEnding ending || ending.Owner is not { } owner) return;
        if (ending.Reaction != null) return; // her reaction (CosmoEndingReactionPatch)
        try
        {
            lines = ending.BuildDialogue(owner);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not build Cosmo's ending dialogue: {ex}");
        }
    }
}

/// <summary>
/// After the player answers, the game clears the ancient dialogue and shows the Proceed option: Cosmo's reaction is
/// added as her lines above it, clicked through like the dialogue before.
/// </summary>
[HarmonyPatch(typeof(NEventRoom), "RefreshEventState")]
public static class CosmoEndingReactionPatch
{
    private static readonly Action<NAncientEventLayout, int> SetLineAndAnimate =
        AccessTools.MethodDelegate<Action<NAncientEventLayout, int>>(AccessTools.Method(typeof(NAncientEventLayout), "SetDialogueLineAndAnimate"));

    [HarmonyPostfix]
    public static void Postfix(NEventRoom __instance, EventModel eventModel)
    {
        if (eventModel is not CosmoEnding { Reaction: { } reaction } || __instance.Layout is not NAncientEventLayout layout) return;
        try
        {
            layout.SetDialogue(reaction);
            TaskHelper.RunSafely(ShowAfterLayout(layout));
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not show Cosmo's reaction: {ex}");
        }
    }

    /// <summary>
    /// Like the layout's own OnSetupComplete: the new line and the Proceed button must be laid out before scrolling to
    /// them, else their sizes read 0 and the content scrolls just below the visible area (no answer, no Proceed).
    /// </summary>
    private static async Task ShowAfterLayout(NAncientEventLayout layout)
    {
        if (!GodotObject.IsInstanceValid(layout) || !layout.IsInsideTree()) return;
        var tree = layout.GetTree();
        for (var i = 0; i < 2; i++) await layout.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (!GodotObject.IsInstanceValid(layout)) return;
        DialogueContainer(layout).ResetSize();
        OptionsContainer(layout).ResetSize();
        Content(layout).ResetSize();
        await layout.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (!GodotObject.IsInstanceValid(layout)) return;
        PrepareNextButton(layout);
        SetLineAndAnimate(layout, 0);
    }

    /// <summary>
    /// The end of the first dialogue hid the "next" label for good and gave its room to the content: both are put back
    /// for her lines that still need a click.
    /// </summary>
    private static void PrepareNextButton(NAncientEventLayout layout)
    {
        if (DialogueContainer(layout).GetChildCount() <= 1) return;
        FakeNextLabel(layout).Visible = true;
        var container = ContentContainer(layout);
        container.Size = new Vector2(container.Size.X, FakeNextButtonContainer(layout).GlobalPosition.Y - container.GlobalPosition.Y);
    }

    private static readonly AccessTools.FieldRef<NAncientEventLayout, MegaLabel> FakeNextLabel =
        AccessTools.FieldRefAccess<NAncientEventLayout, MegaLabel>("_fakeNextButtonLabel");
    private static readonly AccessTools.FieldRef<NAncientEventLayout, Control> FakeNextButtonContainer =
        AccessTools.FieldRefAccess<NAncientEventLayout, Control>("_fakeNextButtonContainer");
    private static readonly AccessTools.FieldRef<NAncientEventLayout, Control> ContentContainer =
        AccessTools.FieldRefAccess<NAncientEventLayout, Control>("_contentContainer");

    private static readonly AccessTools.FieldRef<NAncientEventLayout, VBoxContainer> DialogueContainer =
        AccessTools.FieldRefAccess<NAncientEventLayout, VBoxContainer>("_dialogueContainer");
    private static readonly AccessTools.FieldRef<NAncientEventLayout, VBoxContainer> Content =
        AccessTools.FieldRefAccess<NAncientEventLayout, VBoxContainer>("_content");
    private static readonly AccessTools.FieldRef<NEventLayout, VBoxContainer> OptionsContainerField =
        AccessTools.FieldRefAccess<NEventLayout, VBoxContainer>("_optionsContainer");
    private static VBoxContainer OptionsContainer(NAncientEventLayout layout) => OptionsContainerField(layout);
}

/// <summary>
/// A white screen over everything (the transitions too), kept across rooms: the ending fades into it and out of it,
/// and the victory screen fades it away (<see cref="StrifeGameOverPatch"/>). Visual only.
/// </summary>
public static class StrifeWhiteout
{
    private static CanvasLayer? _layer;
    private static ColorRect? _rect;

    private static ColorRect? Rect()
    {
        if (_rect != null && GodotObject.IsInstanceValid(_rect)) return _rect;
        if (MegaCrit.Sts2.Core.Nodes.NGame.Instance is not { } game) return null;
        _layer = new CanvasLayer { Layer = 128 };
        _rect = new ColorRect
        {
            Color = Colors.White,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(_rect);
        game.AddChild(_layer);
        return _rect;
    }

    /// <summary>Fades to white (and blocks clicks) over <paramref name="seconds"/> (real time).</summary>
    public static async Task FadeIn(float seconds)
    {
        if (MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn || Rect() is not { } rect) return;
        var tween = rect.CreateTween();
        tween.TweenProperty(rect, "modulate:a", 1f, seconds);
        await rect.ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <summary>Fades the white away, then removes it.</summary>
    public static async Task FadeOut(float seconds)
    {
        if (_rect == null || !GodotObject.IsInstanceValid(_rect)) return;
        var rect = _rect;
        var layer = _layer;
        _rect = null;
        _layer = null;
        rect.MouseFilter = Control.MouseFilterEnum.Ignore;
        if (seconds > 0f)
        {
            var tween = rect.CreateTween();
            tween.TweenProperty(rect, "modulate:a", 0f, seconds);
            await rect.ToSignal(tween, Tween.SignalName.Finished);
        }
        if (layer != null && GodotObject.IsInstanceValid(layer)) layer.QueueFree();
    }
}

/// <summary>Relics that block ancients (Wax Choker) don't block the ending: it would have no answers and no way out.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), nameof(MegaCrit.Sts2.Core.Hooks.Hook.ShouldAllowAncient))]
public static class CosmoEndingAlwaysAllowedPatch
{
    [HarmonyPostfix]
    public static void Postfix(AncientEventModel ancient, ref bool __result)
    {
        if (ancient is CosmoEnding) __result = true;
    }
}
