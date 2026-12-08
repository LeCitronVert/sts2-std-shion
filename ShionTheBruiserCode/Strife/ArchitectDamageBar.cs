using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Act 4 Architect's HP is infinite. Since 2026-12-08 his health bar is a Ring bar: it draws
/// <see cref="StrifeArchitect.BarHp"/> / <see cref="StrifeArchitect.BarMax"/> in gold (the Rings left to steal), whatever
/// his real HP is. With no bar (Finish This phase), the total damage he took is shown instead. Visual only.
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class ArchitectDamageBarPatch
{
    private const string LabelName = "StrifeArchitectDamage";
    private const string LastFractionMeta = "strife_ring_fraction";

    private static readonly AccessTools.FieldRef<NHealthBar, Creature> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, MegaLabel> HpLabelRef =
        AccessTools.FieldRefAccess<NHealthBar, MegaLabel>("_hpLabel");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> ForegroundRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_hpForeground");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> MiddlegroundRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_hpMiddleground");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> ForegroundContainerRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_hpForegroundContainer");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> PoisonRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_poisonForeground");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> DoomRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_doomForeground");
    private static readonly AccessTools.FieldRef<NHealthBar, Tween?> MiddlegroundTweenRef =
        AccessTools.FieldRefAccess<NHealthBar, Tween?>("_middlegroundTween");

    private static readonly Color TextColor = new(1f, 0.86f, 0.35f);
    private static readonly Color OutlineColor = new(0.18f, 0.1f, 0f);
    /// <summary>The Ring bar's fill: Ring gold.</summary>
    private static readonly Color RingBarColor = new(1f, 0.78f, 0.18f);

    /// <summary>The bar's shortest fill while Rings are left (as the base game's).</summary>
    private const float MinFill = 12f;

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        if (CreatureRef(__instance) is not { Monster: StrifeArchitect architect }) return;
        var showsBar = architect.ShowsBar;
        if (__instance.HpBarContainer is { } bar) bar.Modulate = showsBar ? Colors.White : Colors.Transparent;

        var label = __instance.GetNodeOrNull<Label>(LabelName);
        if (label == null)
        {
            label = CreateLabel(__instance);
            architect.DamageChanged += _ =>
            {
                if (!GodotObject.IsInstanceValid(__instance)) return;
                Callable.From(__instance.RefreshValues).CallDeferred();
            };
        }
        SetText(label, architect);
        if (showsBar) DrawRingBar(__instance, architect);
    }

    /// <summary>Gold fill for the Rings left; the middleground trails behind it like a lost chunk of HP.</summary>
    private static void DrawRingBar(NHealthBar bar, StrifeArchitect architect)
    {
        var container = ForegroundContainerRef(bar);
        var foreground = ForegroundRef(bar);
        var middleground = MiddlegroundRef(bar);
        if (container == null || foreground == null || middleground == null) return;

        var maxWidth = container.Size.X;
        var fraction = architect.BarMax <= 0 ? 0f : Mathf.Clamp((float)architect.BarHp / architect.BarMax, 0f, 1f);
        var width = architect.BarHp > 0 ? Math.Max(fraction * maxWidth, MinFill) : 0f;
        var offset = width - maxWidth;

        foreground.Visible = architect.BarHp > 0;
        foreground.OffsetRight = offset;
        foreground.SelfModulate = RingBarColor;
        if (PoisonRef(bar) is { } poison) poison.Visible = false;
        if (DoomRef(bar) is { } doom) doom.Visible = false;
        if (HpLabelRef(bar) is { } hpLabel) hpLabel.Text = $"{architect.BarHp}/{architect.BarMax}";

        var last = bar.HasMeta(LastFractionMeta) ? bar.GetMeta(LastFractionMeta).AsSingle() : -1f;
        bar.SetMeta(LastFractionMeta, fraction);
        MiddlegroundTweenRef(bar)?.Kill();
        middleground.Visible = architect.BarHp > 0;
        if (last < 0f || fraction >= last)
        {
            middleground.OffsetRight = offset - 2f;
            return;
        }
        var tween = bar.CreateTween();
        tween.TweenProperty(middleground, "offset_right", offset - 2f, 1.0).SetDelay(0.6)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
        MiddlegroundTweenRef(bar) = tween;
    }

    private static void SetText(Label label, StrifeArchitect architect)
    {
        label.Visible = !architect.ShowsBar;
        var text = new LocString("monsters", "SHIONTHEBRUISER-STRIFE_ARCHITECT.DAMAGE_COUNTER");
        text.Add("Damage", architect.TotalDamage);
        label.Text = text.GetFormattedText();
    }

    private static Label CreateLabel(NHealthBar bar)
    {
        var label = new Label
        {
            Name = LabelName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AnchorLeft = 0f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 1f,
            OffsetLeft = -80f,
            OffsetRight = 80f,
        };
        if (HpLabelRef(bar) is { } hpLabel)
        {
            if (hpLabel.GetThemeFont("font") is { } font) label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", Math.Max(22, hpLabel.GetThemeFontSize("font_size") + 4));
        }
        label.AddThemeColorOverride("font_color", TextColor);
        label.AddThemeColorOverride("font_outline_color", OutlineColor);
        label.AddThemeConstantOverride("outline_size", 10);
        bar.AddChild(label);
        return label;
    }
}
