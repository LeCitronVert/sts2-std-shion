using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Fry's Bad Faith and Damage Debt on the health bar (their power icons stay in the row, for the hover tips):
/// <list type="bullet">
/// <item>Bad Faith: a red "+X" right above the Block icon (where it is when the creature has Block), X being what's left
/// of it this turn.</item>
/// <item>Damage Debt: a "-X" right of the bar that flashes between red and orange, like the pulsing HP segment it also
/// draws. It goes after Seels' Blood number when both are shown (<see cref="BloodHealthBarPatch"/>).</item>
/// </list>
/// Visual only.
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
[HarmonyPriority(Priority.Low)] // After BloodHealthBarPatch, so the Blood label already has its text
public static class FryHealthBarIndicators
{
    private const string BadFaithLabelName = "FryBadFaithLabel";
    private const string DebtLabelName = "FryDamageDebtLabel";
    private const string BloodLabelName = "SeelsBloodLabel";

    private const float LabelGap = 6f;
    private const float BadFaithHeight = 26f;
    private const float BadFaithExtraWidth = 40f;

    private static readonly Color BadFaithColor = new(1f, 0.22f, 0.22f);
    private static readonly Color DebtRed = new(1f, 0.12f, 0.1f);
    private static readonly Color DebtOrange = new(1f, 0.55f, 0.1f);
    private static readonly Color OutlineColor = new(0.22f, 0f, 0f);

    private static readonly AccessTools.FieldRef<NHealthBar, Creature> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, MegaLabel> HpLabelRef =
        AccessTools.FieldRefAccess<NHealthBar, MegaLabel>("_hpLabel");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> BlockContainerRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_blockContainer");
    private static readonly AccessTools.FieldRef<NHealthBar, Vector2> OriginalBlockPositionRef =
        AccessTools.FieldRefAccess<NHealthBar, Vector2>("_originalBlockPosition");

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        var creature = CreatureRef(__instance);
        if (creature is null) return;
        var alive = creature.IsAlive;
        RefreshBadFaith(__instance, alive ? creature.GetPower<BadFaith>()?.DisplayAmount ?? 0 : 0);
        RefreshDebt(__instance, alive && !creature.HasPower<Refuse>() ? creature.GetPowerAmount<DamageDebt>() : 0);
    }

    // ── Bad Faith ────────────────────────────────────────────────────────────

    private static void RefreshBadFaith(NHealthBar bar, int amount)
    {
        var block = BlockContainerRef(bar);
        if (block is null || !GodotObject.IsInstanceValid(block) || block.GetParent() is not Control parent) return;

        var label = parent.GetNodeOrNull<Label>(BadFaithLabelName);
        if (amount <= 0)
        {
            if (label != null) label.Visible = false;
            return;
        }

        label ??= CreateLabel(bar, parent, BadFaithLabelName, BadFaithColor, HorizontalAlignment.Center);
        // The block icon's resting place (it slides in from below when Block is gained)
        var origin = OriginalBlockPositionRef(bar);
        label.Size = new Vector2(block.Size.X + BadFaithExtraWidth, BadFaithHeight);
        label.Position = new Vector2(origin.X - BadFaithExtraWidth / 2f, origin.Y - BadFaithHeight + 2f);
        label.Text = $"+{amount}";
        label.Visible = true;
    }

    // ── Damage Debt ──────────────────────────────────────────────────────────

    private static void RefreshDebt(NHealthBar bar, int amount)
    {
        var container = bar.HpBarContainer;
        if (container is null) return;

        var label = container.GetNodeOrNull<Label>(DebtLabelName);
        if (amount <= 0)
        {
            if (label != null) label.Visible = false;
            return;
        }

        if (label == null)
        {
            // White text tinted by its modulate, which flashes between red and orange
            label = CreateLabel(bar, container, DebtLabelName, Colors.White, HorizontalAlignment.Left);
            label.AnchorLeft = 1f;
            label.AnchorRight = 1f;
            label.AnchorTop = 0f;
            label.AnchorBottom = 1f;
            label.OffsetTop = -8f;
            label.OffsetBottom = 8f;
            StartFlashing(label);
        }

        // After the Blood number when it's there
        var left = LabelGap;
        if (container.GetNodeOrNull<Label>(BloodLabelName) is { Visible: true } blood)
        {
            left += blood.GetMinimumSize().X + LabelGap * 2f;
        }
        label.OffsetLeft = left;
        label.OffsetRight = left + 80f;
        label.Text = $"-{amount}";
        label.Visible = true;
    }

    /// <summary>Red ⇄ orange, looping for as long as the label exists.</summary>
    private static void StartFlashing(Label label)
    {
        label.Modulate = DebtRed;
        var tween = label.CreateTween().SetLoops();
        tween.TweenProperty(label, "modulate", DebtOrange, 0.45).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(label, "modulate", DebtRed, 0.45).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private static Label CreateLabel(NHealthBar bar, Control parent, string name, Color color, HorizontalAlignment alignment)
    {
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var hpLabel = HpLabelRef(bar);
        if (hpLabel != null)
        {
            var font = hpLabel.GetThemeFont("font");
            if (font != null) label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", Math.Max(16, hpLabel.GetThemeFontSize("font_size")));
        }
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", OutlineColor);
        label.AddThemeConstantOverride("outline_size", 8);
        parent.AddChild(label);
        return label;
    }
}
