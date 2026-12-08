using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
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
    /// <summary>"Go back and finish the job."</summary>
    Aggressive,
    /// <summary>"Move on."</summary>
    Pacific,
    /// <summary>Dreamers only: "Go home to Tails Dreamer."</summary>
    Home,
}

/// <summary>
/// The good ending (since 2026-12-08), after the Act 4 Architect falls: the screen goes white, then to a dream like the
/// Mystery Dungeon personality test (scenes/ancients/cosmo_ending.tscn), with "cosmo_ending.mp3". Cosmo talks to each
/// player in the ancient dialogue UI (her lines, the character's narrated thoughts, one line picked at random per group),
/// then offers 2 character-specific answers (3 for the Dreamers) as ancient options. She reacts, then on Proceed the
/// screen fades to white with a sound and the run's victory screen follows, its message depending on the answer.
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

    /// <summary>The key of that player's lines: their character, Gunvolt or Copen for the duo, else OTHER.</summary>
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
        _ => "OTHER",
    };

    private static bool IsDreamer(string key) => key is "SHION" or "SLAL" or "SEELS" or "FRY";

    /// <summary>Which of the four "inner reaction" groups their thoughts come from.</summary>
    private static string InnerGroup(string key) => key switch
    {
        "IRONCLAD" or "SILENT" or "SHION" or "FRY" or "COPEN" => "DOUBT",
        "FOOL" or "REGENT" or "SEELS" or "SLAL" => "RELIEF",
        "NECROBINDER" or "DEFECT" or "GUNVOLT" => "UNEASE",
        _ => "OTHER",
    };

    /// <summary>Whether Cosmo (not Neow) welcomed the party at the start of this run.</summary>
    private static bool CosmoGreetedThisRun(Player player)
    {
        var acts = player.RunState.Acts;
        if (acts.Count == 0) return false;
        var rooms = CosmoAccess.Rooms(acts[0]);
        return rooms is { HasAncient: true } && rooms.Ancient is Cosmo;
    }

    // ── Dialogue ───────────────────────────────────────────────────────────────

    private const int Alternatives = 3;

    private LocString Loc(string key) => new(LocTable, $"{Id.Entry}.{key}");

    private LocString Pick(string key, Rng rng) => Loc($"{key}.{rng.NextInt(Alternatives)}");

    /// <summary>
    /// Cosmo's greeting, the character's reaction, her congratulations, their inner reaction, her question: one line
    /// at random from each group. Local and cosmetic (chaotic RNG), like the game's ancient dialogue.
    /// </summary>
    internal IReadOnlyList<AncientDialogueLine> BuildDialogue(Player owner)
    {
        var rng = Rng.Chaotic;
        var key = KeyOf(owner);
        var reaction = IsDreamer(key) ? "REACTION.DREAMER" : CosmoGreetedThisRun(owner) ? "REACTION.GREETED" : "REACTION.STRANGER";
        List<(LocString Text, AncientDialogueSpeaker Speaker)> lines =
        [
            (Pick("lines.GREETING", rng), AncientDialogueSpeaker.Ancient),
            (Pick($"lines.{reaction}", rng), AncientDialogueSpeaker.Character),
            (Pick("lines.CONGRATS", rng), AncientDialogueSpeaker.Ancient),
            (Pick($"lines.INNER.{InnerGroup(key)}", rng), AncientDialogueSpeaker.Character),
            (Loc("lines.QUESTION"), AncientDialogueSpeaker.Ancient),
        ];
        return lines.Select((line, i) => new AncientDialogueLine("")
        {
            LineText = line.Text,
            Speaker = line.Speaker,
            NextButtonText = i < lines.Count - 1 ? Loc($"next.{i}") : null,
        }).ToList();
    }

    // ── Options ────────────────────────────────────────────────────────────────

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner!;
        var key = KeyOf(owner);
        List<EventOption> options =
        [
            Option(CosmoEndingChoice.Aggressive, $"options.AGGRESSIVE.{key}"),
            Option(CosmoEndingChoice.Pacific, $"options.PACIFIC.{key}"),
        ];
        if (IsDreamer(key))
        {
            // Shion: her usual line or her Berserk one, 50/50
            var home = key == "SHION" && Rng.NextBool() ? "SHION_BERSERK" : key;
            options.Add(Option(CosmoEndingChoice.Home, $"options.HOME.{home}"));
        }
        return options;
    }

    private EventOption Option(CosmoEndingChoice choice, string titleKey) =>
        new EventOption(this, () => Choose(choice), Loc($"{titleKey}.title"),
            Loc($"options.{choice.ToString().ToUpperInvariant()}.description"), titleKey, Array.Empty<IHoverTip>());

    /// <summary>Cosmo answers (a random line for that kind of answer); then only Proceed is left.</summary>
    private Task Choose(CosmoEndingChoice choice)
    {
        Choices[Owner!.NetId] = choice;
        var answer = Pick($"answers.{choice.ToString().ToUpperInvariant()}", Rng);
        Reaction = answer;
        var proceed = new EventOption(this, Proceed, Loc("options.PROCEED.title"), Loc("options.PROCEED.description"),
            "PROCEED", Array.Empty<IHoverTip>());
        SetEventState(answer, [proceed]);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Her answer to the player's choice. The ancient screen has no description box, so it's shown as one more line of
    /// hers once the options change (<see cref="CosmoEndingReactionPatch"/>).
    /// </summary>
    internal LocString? Reaction { get; private set; }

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
/// added as her line above it.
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
            layout.SetDialogue([new AncientDialogueLine("") { LineText = reaction, Speaker = AncientDialogueSpeaker.Ancient }]);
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
        SetLineAndAnimate(layout, 0);
    }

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
