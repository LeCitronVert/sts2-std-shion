using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Temporary Damage (the Procuror's fight) on the health bar, drawn like Doom: a dark purple segment from the left end
/// of the bar up to X HP, over the HP segment. Once the HP is at or under X (Stunned at the end of the enemy turn), it
/// covers the whole HP segment, like a lethal Doom. A copy of the game's Doom segment, tinted darker.
/// The power icon (with its amount) stays. Visual only.
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class TemporaryDamageHealthBarPatch
{
    private const string SegmentName = "ProcurorTemporaryDamageForeground";

    /// <summary>Same minimum width as the game's foreground (NHealthBar._minSize).</summary>
    private const float MinHpWidth = 12f;

    /// <summary>Darker than Doom's purple.</summary>
    private static readonly Color SegmentColor = new(0.28f, 0.06f, 0.42f); //todo : choose value

    private static readonly AccessTools.FieldRef<NHealthBar, Creature> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> DoomForegroundRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_doomForeground");
    private static readonly Func<NHealthBar, float> MaxFgWidth =
        AccessTools.MethodDelegate<Func<NHealthBar, float>>(AccessTools.PropertyGetter(typeof(NHealthBar), "MaxFgWidth"));

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        var creature = CreatureRef(__instance);
        var doom = DoomForegroundRef(__instance);
        if (creature is null || doom is null || !GodotObject.IsInstanceValid(doom)) return;
        var mask = doom.GetParent();
        if (mask is null) return;

        var temporary = creature.IsAlive && !creature.HpDisplay.IsInfinite() ? creature.GetPowerAmount<TemporaryDamagePower>() : 0;
        var segment = mask.GetNodeOrNull<NinePatchRect>(SegmentName);

        if (temporary <= 0 || creature.MaxHp <= 0 || creature.CurrentHp <= 0)
        {
            if (segment != null) segment.Visible = false;
            return;
        }

        segment ??= CreateSegment(doom, mask);

        // Same maths as NHealthBar.GetFgWidth; offsets are relative to the full-width anchors, like Doom's
        var width = MaxFgWidth(__instance);
        var hpEnd = Math.Max((float)creature.CurrentHp / creature.MaxHp * width, MinHpWidth);
        var end = temporary >= creature.CurrentHp
            ? hpEnd
            : Math.Min(Math.Max((float)temporary / creature.MaxHp * width, MinHpWidth) + segment.PatchMarginRight, hpEnd);

        segment.Visible = true;
        segment.OffsetLeft = 0f;
        segment.OffsetRight = end - width;
    }

    private static NinePatchRect CreateSegment(Control doom, Node mask)
    {
        // Copy of the Doom segment: same texture, patch margins, anchors and height
        var segment = (NinePatchRect)doom.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.UseInstantiation));
        segment.Name = SegmentName;
        segment.UniqueNameInOwner = false;
        segment.SelfModulate = SegmentColor;
        segment.Modulate = Colors.White;
        segment.MouseFilter = Control.MouseFilterEnum.Ignore;
        segment.AnchorLeft = 0f;
        segment.AnchorRight = 1f;
        mask.AddChild(segment);
        mask.MoveChild(segment, doom.GetIndex() + 1); // over HP and Doom
        return segment;
    }
}
