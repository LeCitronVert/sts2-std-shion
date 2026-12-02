using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Main menu overlay listing the seven Chaos Emeralds; locked ones are shown as dark silhouettes.
/// Built from plain Godot nodes so it doesn't need script registration.
/// </summary>
public static class ChaosEmeraldsScreen
{
    private const string Table = "main_menu_ui";
    private const int IconSize = 128;
    private const int CharacterIconSize = 56;
    private const int ComboIconSize = 36;
    private const int ScreenZIndex = 100;

    private static readonly Color LockedModulate = new(0.08f, 0.08f, 0.08f, 0.9f);

    public static Control Create(Font? font)
    {
        var root = new Control { Name = "ChaosEmeraldsScreen", MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = ScreenZIndex };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.8f), MouseFilter = Control.MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        dim.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close(root);
        };
        root.AddChild(dim);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 32);
        center.AddChild(column);

        column.AddChild(MakeLabel(Loc("SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.title"), font, 56));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 24);
        column.AddChild(row);

        var showCombo = Strife.StrifeScores.HasFacedArchitect;
        foreach (var color in ChaosEmeraldHelper.AllColors)
        {
            row.AddChild(MakeEmeraldSlot(color, font, showCombo));
        }

        var unlockedCount = ChaosEmeraldHelper.AllColors.Count(ChaosEmeraldHelper.IsUnlocked);
        var progress = new LocString(Table, "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.progress");
        progress.Add("Unlocked", unlockedCount);
        progress.Add("Total", ChaosEmeraldHelper.AllColors.Length);
        column.AddChild(MakeLabel(progress.GetFormattedText(), font, 32));

        // Act 4: best damage dealt to the Architect, once he was "defeated" at least once
        if (Strife.StrifeScores.HasDefeatedArchitect)
        {
            column.AddChild(MakeLabel(Loc("SHIONTHEBRUISER-STRIFE_SCORES.title"), font, 36));
            foreach (var (character, multiplayer, damage) in Strife.StrifeScores.AllBest())
            {
                column.AddChild(MakeLabel(Strife.StrifeScores.FormatBestLine(character, multiplayer, damage), font, 24));
            }
        }

        var back = new Button
        {
            Text = Loc("SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.back"),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(240, 64),
        };
        if (font != null) back.AddThemeFontOverride("font", font);
        back.AddThemeFontSizeOverride("font_size", 32);
        back.Pressed += () => Close(root);
        column.AddChild(back);

        return root;
    }

    private static Control MakeEmeraldSlot(Enums.ChaosEmeraldColor color, Font? font, bool showCombo)
    {
        var unlocked = ChaosEmeraldHelper.IsUnlocked(color);
        var relic = ChaosEmeraldHelper.SoloRelic(color);

        var slot = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        slot.AddThemeConstantOverride("separation", 8);

        // The characters who seek this emerald by default, each under the (removed) combo "Chaos Emeralds" icon
        var characters = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        characters.AddThemeConstantOverride("separation", 4);
        foreach (var character in ModelDb.AllCharacters.Where(c => ChaosEmeraldHelper.ColorFor(c) == color))
        {
            characters.AddChild(MakeCharacterColumn(character, color, showCombo));
        }
        slot.AddChild(characters);

        var icon = new TextureRect
        {
            Texture = relic.Icon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            Modulate = unlocked ? Colors.White : LockedModulate,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        slot.AddChild(icon);

        IEnumerable<IHoverTip> tips = unlocked
            ? relic.HoverTips
            : [new HoverTip(new LocString(Table, "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.locked_title"),
                new LocString(Table, "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.locked_description"))];
        AddHoverTips(icon, tips);

        var name = unlocked ? relic.Title.GetFormattedText() : Loc("SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.locked_title");
        slot.AddChild(MakeLabel(name, font, 22));
        return slot;
    }

    private static Control MakeCharacterColumn(CharacterModel character, Enums.ChaosEmeraldColor color, bool showCombo)
    {
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        column.AddThemeConstantOverride("separation", 2);

        if (showCombo)
        {
            var won = Strife.StrifeScores.HasDefeatedArchitectWith(character);
            var combo = new TextureRect
            {
                Texture = GD.Load<Texture2D>($"emeralds/emerald_combo_{ChaosEmeraldHelper.ColorKey(color)}.png".RelicImagePath()),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(ComboIconSize, ComboIconSize),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                // Solid black until this character beat the Architect
                SelfModulate = won ? Colors.White : Colors.Black,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };
            var title = new LocString(Table, "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.true_final_title");
            title.Add("Character", Strife.StrifeDialogueEvent.ClassName(character));
            var description = new LocString(Table, won
                ? "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.true_final_won"
                : "SHIONTHEBRUISER-CHAOS_EMERALDS_SCREEN.true_final_not_won");
            AddHoverTips(combo, [new HoverTip(title, description)]);
            column.AddChild(combo);
        }

        column.AddChild(new TextureRect
        {
            Texture = character.IconTexture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(CharacterIconSize, CharacterIconSize),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return column;
    }

    private static void AddHoverTips(Control control, IEnumerable<IHoverTip> tips)
    {
        control.MouseEntered += () =>
        {
            // Tips live in NGame's HoverTipsContainer, so they must out-rank the screen's ZIndex to draw on top of it.
            var tipSet = NHoverTipSet.CreateAndShow(control, tips, HoverTipAlignment.Right);
            if (tipSet != null) tipSet.ZIndex = ScreenZIndex + 1;
        };
        control.MouseExited += () => NHoverTipSet.Remove(control);
    }

    private static Label MakeLabel(string text, Font? font, int size)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (font != null) label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static string Loc(string key) => new LocString(Table, key).GetFormattedText();

    private static void Close(Control root)
    {
        NHoverTipSet.Clear();
        root.QueueFree();
    }
}
