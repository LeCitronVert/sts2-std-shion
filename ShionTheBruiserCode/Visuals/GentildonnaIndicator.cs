using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Gentildonna's Challenge (Tracen Rivalry), shown above the energy counter during the Boss fight it's for: Gentildonna's
/// head and the progress ("value/goal", or "value/best teammate" for the multiplayer comparisons), red while unfulfilled,
/// green once fulfilled. Sits above Slal's Random and Shion's Crit Hit Rate indicators when they're shown.
/// Hovering it shows "Gentildonna's Challenge" with the challenge and its progress. Polled, visual only.
/// </summary>
[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter._Ready))]
public static class GentildonnaIndicatorPatch
{
    private const string NodeName = "DreamersGentildonnaIndicator";
    private static readonly string[] BelowNodeNames = ["DreamersRandomIndicator", "CritIndicator"];
    private const float IconSize = 48f;
    private const float VerticalGap = 6f;
    private const float PollInterval = 0.15f;

    private static readonly Color Unfulfilled = new(1f, 0.35f, 0.3f);
    private static readonly Color Fulfilled = new(0.45f, 1f, 0.4f);

    private static string IconPath => Path.Join(MainFile.ResPath, "images", "ui", "gentildonna_challenge.png");

    private static readonly AccessTools.FieldRef<NEnergyCounter, Player> PlayerRef =
        AccessTools.FieldRefAccess<NEnergyCounter, Player>("_player");

    private static GentildonnasChallenge? ActiveChallenge(Player player) =>
        CombatManager.Instance.IsInProgress
            ? player.Relics.OfType<GentildonnasChallenge>().FirstOrDefault(r => r.IsActive)
            : null;

    [HarmonyPostfix]
    public static void Postfix(NEnergyCounter __instance)
    {
        if (TestMode.IsOn) return;
        var player = PlayerRef(__instance);
        if (player == null) return;
        if (__instance.GetNodeOrNull<MegaLabel>("Label") is not { } energyLabel) return;

        var box = new HBoxContainer { Name = NodeName, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        box.AddThemeConstantOverride("separation", 2);
        box.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Exists(IconPath) ? GD.Load<Texture2D>(IconPath) : null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var label = (MegaLabel)energyLabel.Duplicate();
        label.UniqueNameInOwner = false;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.CustomMinimumSize = new Vector2(IconSize, IconSize);
        box.AddChild(label);
        __instance.AddChild(box);

        var lastText = "";
        void Poll()
        {
            if (!GodotObject.IsInstanceValid(box) || !GodotObject.IsInstanceValid(label)) return;
            var challenge = ActiveChallenge(player);
            box.Visible = challenge != null;
            if (challenge == null) return;

            var progress = challenge.CurrentProgress;
            var other = progress.IsComparison ? progress.BestTeammate : progress.Goal;
            var text = $"{progress.Value:0}/{other:0}";
            if (text != lastText)
            {
                lastText = text;
                label.SetTextAutoSize(text);
            }
            label.SelfModulate = progress.Fulfilled ? Fulfilled : Unfulfilled;

            // Centered above the energy counter, above the other indicators that are shown
            var top = 0f;
            foreach (var name in BelowNodeNames)
            {
                if (__instance.GetNodeOrNull<Control>(name) is { Visible: true } below) top = Math.Min(top, below.Position.Y);
            }
            box.Position = new Vector2((__instance.Size.X - box.Size.X) * 0.5f, top - box.Size.Y - VerticalGap);
        }

        box.MouseEntered += () =>
        {
            if (ActiveChallenge(player) is not { } challenge) return;
            var tip = new HoverTip(new LocString("relics", $"{challenge.Id.Entry}.title"), challenge.IndicatorDescription());
            NHoverTipSet.CreateAndShow(box, tip)?.SetGlobalPosition(box.GlobalPosition + new Vector2(-70f, -200f));
        };
        box.MouseExited += () => NHoverTipSet.Remove(box);

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        box.AddChild(timer);
        Poll();
    }
}
