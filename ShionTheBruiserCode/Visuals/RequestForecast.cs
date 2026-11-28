using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Request forecast, like Final Fantasy X's turn order: a narrow column on the left of the screen (under the multiplayer
/// player list when there is one) listing the pending Requests of every player, soonest first. One row per (turns left,
/// player): the number of turns, the player's character icon (and name when two players play the same character), then
/// every effect that triggers that turn as intent icon + amount. Hovering a row shows the Requests' cards.
/// <para>Short by default (<see cref="CompactRows"/> rows, the rest scrolls with the mouse wheel). The header is a button:
/// clicking it (or selecting it with a controller) shows more rows; with a controller, up/down scroll while it's focused.</para>
/// Requested powers aren't shown in the buff row anymore (<see cref="RequestedPowerIconPatch"/>). Visual only.
/// </summary>
[HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi._Ready))]
public static class RequestForecast
{
    private const string PanelName = "FryRequestForecast";
    private const float Width = 250f;
    private const float RowHeight = 50f;
    private const float RowGap = 4f;
    private const float HeaderHeight = 30f;
    private const int CompactRows = 3;
    private const int ExpandedRows = 7;
    private const float Left = 14f;
    private const float DefaultTop = 330f;
    private const float IconSize = 26f;
    private const float PollInterval = 0.25f;
    private const float Margin = 12f;

    private static readonly Color PanelColor = new(0.05f, 0.04f, 0.1f, 0.72f);
    private static readonly Color RowColor = new(0.16f, 0.12f, 0.28f, 0.85f);
    private static readonly Color SoonColor = new(0.42f, 0.2f, 0.55f, 0.92f);
    private static readonly Color TextColor = new(1f, 0.96f, 0.86f);

    private static readonly Dictionary<RequestIcon, string> IntentSprites = new()
    {
        [RequestIcon.Attack] = "atlases/intent_atlas.sprites/attack/intent_attack_2.tres",
        [RequestIcon.Block] = "atlases/intent_atlas.sprites/intent_defend.tres",
        [RequestIcon.Debuff] = "atlases/intent_atlas.sprites/intent_debuff.tres",
        [RequestIcon.Buff] = "atlases/intent_atlas.sprites/intent_buff.tres",
        [RequestIcon.Draw] = "atlases/intent_atlas.sprites/intent_buff.tres",
        [RequestIcon.Card] = "atlases/intent_atlas.sprites/intent_status_card.tres",
    };

    private sealed record Row(int Turns, Player Player, List<Requested> Requests);

    [HarmonyPostfix]
    public static void Postfix(NCombatUi __instance)
    {
        var ui = __instance;
        __instance.GetNodeOrNull(PanelName)?.QueueFree();

        var panel = new PanelContainer { Name = PanelName, MouseFilter = Control.MouseFilterEnum.Pass, Visible = false };
        panel.AddThemeStyleboxOverride("panel", Box(PanelColor, 10, 6));
        __instance.AddChild(panel);
        panel.Position = new Vector2(Left, DefaultTop);
        panel.Size = new Vector2(Width, 0f);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);

        var expanded = false;
        var header = new Button
        {
            Text = new LocString("static_hover_tips", "SHIONTHEBRUISER-REQUEST_FORECAST.title").GetFormattedText(),
            FocusMode = Control.FocusModeEnum.All,
            Flat = true,
            CustomMinimumSize = new Vector2(Width - 12f, HeaderHeight),
            Alignment = HorizontalAlignment.Left,
        };
        header.AddThemeColorOverride("font_color", TextColor);
        header.AddThemeFontSizeOverride("font_size", 18);
        column.AddChild(header);

        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            FollowFocus = true,
            CustomMinimumSize = new Vector2(Width - 12f, 0f),
        };
        column.AddChild(scroll);
        var rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation", (int)RowGap);
        scroll.AddChild(rows);

        string? shown = null;
        Control? multiplayerList = null;

        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(panel)) return;
            var data = Collect();
            panel.Visible = data.Count > 0;
            if (data.Count == 0)
            {
                shown = null;
                return;
            }

            var key = string.Join("|", data.Select(r =>
                $"{r.Turns}:{r.Player.NetId}:" + string.Join(",", r.Requests.SelectMany(q => q.Preview?.Entries ?? [])
                    .Select(e => $"{e.Icon}{e.Amount()}x{e.Hits}"))));
            if (key != shown)
            {
                // Only marked as shown once built: a failed rebuild is retried on the next poll instead of leaving the list empty
                shown = null;
                Rebuild(rows, data);
                shown = key;
            }

            // Under the relics, and under the multiplayer player rows when there are some. The container itself can't be
            // used: it's there (empty) in solo too, and its rect can reach the bottom of the screen
            multiplayerList ??= FindMultiplayerList();
            var top = DefaultTop;
            if (NRun.Instance?.GlobalUi?.RelicInventory is { } relics && GodotObject.IsInstanceValid(relics))
            {
                // The game's own reference (the multiplayer player list sits there)
                top = Math.Max(top, relics.GetBottomOfInventory().Y + Margin);
            }
            if (multiplayerList != null && GodotObject.IsInstanceValid(multiplayerList) && multiplayerList.IsVisibleInTree())
            {
                foreach (var state in multiplayerList.GetChildren().OfType<NMultiplayerPlayerState>().Where(n => n.IsVisibleInTree()))
                {
                    top = Math.Max(top, state.GetGlobalRect().End.Y + Margin);
                }
            }

            // Always above the energy counter (and the draw pile under it): fewer rows when there isn't room
            var bottom = ui.GetViewportRect().Size.Y * 0.62f;
            if (ui.EnergyCounterContainer is { } energy && GodotObject.IsInstanceValid(energy))
            {
                bottom = energy.GetGlobalRect().Position.Y - Margin;
            }
            var chrome = HeaderHeight + 4f + 12f;
            var fitting = Math.Max(1, (int)((bottom - top - chrome) / (RowHeight + RowGap)));
            var visibleRows = Math.Min(Math.Min(data.Count, expanded ? ExpandedRows : CompactRows), fitting);
            scroll.CustomMinimumSize = new Vector2(Width - 12f, visibleRows * (RowHeight + RowGap));
            header.Text = new LocString("static_hover_tips", "SHIONTHEBRUISER-REQUEST_FORECAST.title").GetFormattedText()
                          + (data.Count > visibleRows ? $"  ▼ {data.Count}" : expanded && data.Count > CompactRows ? "  ▲" : "");
            panel.ResetSize();

            var height = chrome + visibleRows * (RowHeight + RowGap);
            panel.GlobalPosition = new Vector2(Left, Math.Max(0f, Math.Min(top, bottom - height)));
        }

        void Toggle()
        {
            expanded = !expanded;
            Refresh();
        }

        header.Pressed += Toggle;
        header.GuiInput += inputEvent =>
        {
            // The game's controller "select" isn't Godot's ui_accept; up/down scroll the list while the header is focused
            if (inputEvent.IsActionPressed("ui_select"))
            {
                Toggle();
                header.AcceptEvent();
            }
            else if (inputEvent.IsActionPressed("ui_down"))
            {
                scroll.ScrollVertical += (int)(RowHeight + RowGap);
                header.AcceptEvent();
            }
            else if (inputEvent.IsActionPressed("ui_up"))
            {
                scroll.ScrollVertical -= (int)(RowHeight + RowGap);
                header.AcceptEvent();
            }
        };
        header.MouseEntered += () => ShowHeaderTip(header);
        header.FocusEntered += () => ShowHeaderTip(header);
        header.MouseExited += () => NHoverTipSet.Remove(header);
        header.FocusExited += () => NHoverTipSet.Remove(header);

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Refresh;
        panel.AddChild(timer);

        void OnCombatStateChanged(CombatState _) => Callable.From(Refresh).CallDeferred();
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        panel.TreeExiting += () => CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
        Refresh();
    }

    private static void ShowHeaderTip(Control header)
    {
        NHoverTipSet.CreateAndShow(header, new HoverTip(
                new LocString("static_hover_tips", "SHIONTHEBRUISER-REQUEST_FORECAST.title"),
                new LocString("static_hover_tips", "SHIONTHEBRUISER-REQUEST_FORECAST.description")))
            ?.SetGlobalPosition(header.GlobalPosition + new Vector2(Width + 8f, 0f));
    }

    private static List<Row> Collect()
    {
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.DebugOnlyGetState() is not { } state) return [];
        return state.Players
            .Where(p => p.Creature.IsAlive)
            .SelectMany(p => p.Creature.Powers.OfType<Requested>().Select(r => (Player: p, Request: r)))
            .GroupBy(t => (t.Request.Amount, t.Player))
            .Select(g => new Row(g.Key.Amount, g.Key.Player, g.Select(t => t.Request).ToList()))
            .OrderBy(r => r.Turns)
            .ThenBy(r => state.Players.ToList().IndexOf(r.Player))
            .ToList();
    }

    private static Control? FindMultiplayerList()
    {
        if (NRun.Instance?.GlobalUi is not { } root) return null;
        var stack = new Stack<Node>([root]);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node is NMultiplayerPlayerStateContainer container) return container;
            foreach (var child in node.GetChildren()) stack.Push(child);
        }
        return null;
    }

    private static void Rebuild(VBoxContainer rows, List<Row> data)
    {
        foreach (var child in rows.GetChildren()) child.QueueFree();

        var players = data.Select(r => r.Player).Distinct().ToList();
        var allPlayers = players.FirstOrDefault()?.Creature.CombatState?.Players ?? [];
        var soonest = data[0].Turns;
        foreach (var row in data)
        {
            var doubled = allPlayers.Count(p => p.Character.Id == row.Player.Character.Id) > 1;
            rows.AddChild(BuildRow(row, doubled, row.Turns == soonest));
        }
    }

    private static Control BuildRow(Row row, bool showName, bool soonest)
    {
        var box = new PanelContainer { CustomMinimumSize = new Vector2(0f, RowHeight), MouseFilter = Control.MouseFilterEnum.Pass };
        box.AddThemeStyleboxOverride("panel", Box(soonest ? SoonColor : RowColor, 6, 4));

        var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 6);
        box.AddChild(line);

        // Turns left
        line.AddChild(MakeLabel(row.Turns.ToString(), 24, new Vector2(24f, 0f), HorizontalAlignment.Center));

        // Player
        if (CharacterIcon(row.Player) is { } icon)
        {
            line.AddChild(new TextureRect
            {
                Texture = icon,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(34f, 34f),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        else
        {
            // A character without a top bar icon (other mods): its initial
            var title = CharacterTitle(row.Player);
            line.AddChild(MakeLabel(title.Length > 0 ? title[..1] : "?", 22, new Vector2(34f, 0f), HorizontalAlignment.Center));
        }
        if (showName)
        {
            var name = MakeLabel(SlalMechanicsHelper.GetPlayerName(row.Player), 13, new Vector2(48f, 0f), HorizontalAlignment.Left);
            name.ClipText = true;
            line.AddChild(name);
        }

        // Effects: intent icon + amount, wrapping when there are many
        var effects = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        effects.AddThemeConstantOverride("h_separation", 4);
        effects.AddThemeConstantOverride("v_separation", 0);
        line.AddChild(effects);
        foreach (var entry in row.Requests.SelectMany(r => r.Preview?.Entries ?? []))
        {
            var cell = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeConstantOverride("separation", 1);
            if (IntentTexture(entry.Icon) is { } texture)
            {
                cell.AddChild(new TextureRect
                {
                    Texture = texture,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    CustomMinimumSize = new Vector2(IconSize, IconSize),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
            }
            var amount = entry.Amount();
            var text = amount is { } value ? (entry.Hits > 1 ? $"{value}×{entry.Hits}" : value.ToString()) : "";
            if (entry.Icon == RequestIcon.Draw) text = amount is { } draw ? $"+{draw}" : "+";
            if (text.Length > 0) cell.AddChild(MakeLabel(text, 16, Vector2.Zero, HorizontalAlignment.Left));
            effects.AddChild(cell);
        }

        // Hover: the Requests' cards
        var tips = row.Requests.Select(r => r.SourceCard).OfType<CardModel>().DistinctBy(c => c.Id)
            .Select(c => (IHoverTip)HoverTipFactory.FromCard(c)).ToList();
        if (tips.Count > 0)
        {
            box.MouseEntered += () => NHoverTipSet.CreateAndShow(box, tips)?.SetGlobalPosition(box.GlobalPosition + new Vector2(Width + 8f, -40f));
            box.MouseExited += () => NHoverTipSet.Remove(box);
            box.TreeExiting += () => NHoverTipSet.Remove(box);
        }
        return box;
    }

    private static Label MakeLabel(string text, int size, Vector2 minSize, HorizontalAlignment alignment)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = minSize,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", TextColor);
        label.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.02f, 0.12f));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }

    private static Texture2D? CharacterIcon(Player player)
    {
        try { return player.Character.IconTexture; }
        catch (Exception) { return null; }
    }

    private static string CharacterTitle(Player player)
    {
        try { return player.Character.Title.GetFormattedText(); }
        catch (Exception) { return ""; }
    }

    private static readonly Dictionary<RequestIcon, Texture2D?> IntentCache = new();

    private static Texture2D? IntentTexture(RequestIcon icon)
    {
        // The game can free the intent atlas textures between combats: a cached one may be disposed, so reload it then
        if (IntentCache.TryGetValue(icon, out var cached) && (cached is null || GodotObject.IsInstanceValid(cached))) return cached;
        var path = ImageHelper.GetImagePath(IntentSprites[icon]);
        var texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        IntentCache[icon] = texture;
        return texture;
    }

    private static StyleBoxFlat Box(Color color, int radius, int margin) => new()
    {
        BgColor = color,
        CornerRadiusTopLeft = radius,
        CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius,
        CornerRadiusBottomRight = radius,
        ContentMarginLeft = margin,
        ContentMarginRight = margin,
        ContentMarginTop = margin,
        ContentMarginBottom = margin,
    };
}

/// <summary>Requested isn't added to the creature's power row anymore (it's in the <see cref="RequestForecast"/>).</summary>
[HarmonyPatch(typeof(NPowerContainer), "Add")]
public static class RequestedPowerIconPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PowerModel power) => power is not Requested;
}
