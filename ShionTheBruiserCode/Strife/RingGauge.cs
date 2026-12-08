using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// A player's Rings (<see cref="Rings"/>) as a straight yellow gauge above the head, like Gunvolt's EP gauge in the Copen
/// and Gunvolt mod: fixed length, its max the higher of <see cref="MinScale"/> and the current Rings (so it's full from
/// <see cref="MinScale"/> Rings up), a divider every <see cref="DividerStep"/> Rings on that scale (none past <see cref="MaxDividers"/> of them), and the Rings the
/// enemies' attack intents would use up this turn pulsing red at the end of the fill. A pixel-art "RINGS" title
/// (<c>ui/ring_title.png</c>) sits above its left end, and the count, in pixel-art digits (<c>ui/ring_digits.png</c>),
/// to the right of the gauge.
/// Shown in a fight while they have Rings or hold Super Form (like <see cref="RingTopBar"/>); greyed while Super Form
/// has their protection turned off. Hidden with the health bar. Visual only (polled, no side effects).
/// </summary>
public sealed class RingGauge
{
    /// <summary>The gauge's max when the Rings are below it; above it the max is the Rings themselves.</summary>
    public const int MinScale = 100;
    public const int DividerStep = 50;
    /// <summary>More dividers than this and none are drawn.</summary>
    public const int MaxDividers = 20;

    private const float Length = 200f;
    private const float Thickness = 12f;
    private const float OutlineWidth = 3f;
    /// <summary>Gap between the gauge's bottom and the top of the body.</summary>
    private const float HeadGap = 28f;
    private const float ForecastPeriod = 1.8f;
    private const float PollInterval = 0.1f;
    /// <summary>Height of the "RINGS" title above the gauge's left end.</summary>
    private const float TitleHeight = 22f;
    private const float TitleGap = 4f;
    /// <summary>The digit atlas: 0-9 left to right, each <see cref="DigitWidth"/> x <see cref="DigitHeight"/> texels.</summary>
    private const int DigitWidth = 8;
    private const int DigitHeight = 11;
    private const float DigitScale = 2f;
    /// <summary>Gap between the gauge's right end (outline included) and the count.</summary>
    private const float NumberGap = 6f;

    private static readonly string TitlePath = "ui/ring_title.png".ImagePath();
    private static readonly string DigitsPath = "ui/ring_digits.png".ImagePath();

    private static readonly Color Fill = new("ffd21a");
    private static readonly Color FillHighlight = new("fff3a6");
    private static readonly Color OffFill = new("9a9a9a");
    private static readonly Color OffHighlight = new("d0d0d0");
    private static readonly Color Outline = new("2a1e00");
    private static readonly Color Track = new(0.12f, 0.1f, 0.04f, 0.85f);
    private static readonly Color Forecast = new("ff1a1a");
    private static readonly Color Divider = new(0f, 0f, 0f, 0.6f);

    private readonly NCreature _node;
    private readonly Creature _creature;
    private readonly Node2D _root;
    private readonly Node2D _canvas;
    /// <summary>Only when the digit atlas is missing.</summary>
    private readonly Label? _label;
    private readonly Texture2D? _digits;
    private readonly Control _hover;
    private readonly float _hoverBaseWidth;

    private int _rings;
    private int _forecast;
    private int _scale = MinScale;
    private bool _protecting;
    private (int Rings, int Forecast, bool Protecting)? _last;

    private RingGauge(NCreature node, Rect2 bounds)
    {
        _node = node;
        _creature = node.Entity;

        var center = new Vector2(bounds.Position.X + bounds.Size.X / 2f, bounds.Position.Y - HeadGap - Thickness / 2f);
        _root = new Node2D { Name = "StrifeRingGauge", Position = center, ZIndex = 5, Visible = false };

        _canvas = new Node2D();
        _canvas.Draw += Draw;
        _root.AddChild(_canvas);

        // The "RINGS" title above the left end (pixel art, scaled down)
        var titleBottom = -Thickness / 2f - OutlineWidth - TitleGap;
        var titleWidth = 0f;
        if (ResourceLoader.Exists(TitlePath))
        {
            var texture = GD.Load<Texture2D>(TitlePath);
            var scale = TitleHeight / texture.GetHeight();
            titleWidth = texture.GetWidth() * scale;
            _root.AddChild(new Sprite2D
            {
                Name = "StrifeRingGaugeTitle",
                Texture = texture,
                Centered = false,
                Scale = new Vector2(scale, scale),
                Position = new Vector2(-Length / 2f - OutlineWidth, titleBottom - TitleHeight),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            });
        }

        // The count right of the gauge, in pixel-art digits drawn with the bar (a plain label if the atlas is missing)
        if (ResourceLoader.Exists(DigitsPath))
        {
            _digits = GD.Load<Texture2D>(DigitsPath);
            _canvas.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        }
        else
        {
            _label = new Label
            {
                Size = new Vector2(120f, TitleHeight),
                Position = new Vector2(Length / 2f + OutlineWidth + NumberGap, -TitleHeight / 2f),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            if (ResourceLoader.Exists("res://fonts/kreon_bold.ttf"))
                _label.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://fonts/kreon_bold.ttf"));
            _label.AddThemeFontSizeOverride("font_size", 18);
            _label.AddThemeColorOverride("font_color", Colors.White);
            _label.AddThemeColorOverride("font_outline_color", Colors.Black);
            _label.AddThemeConstantOverride("outline_size", 5);
            _root.AddChild(_label);
        }

        // Hover area: the title, the bar and its number (widened to the number in Poll)
        var hoverTop = titleWidth > 0f ? titleBottom - TitleHeight : Math.Min(-TitleHeight / 2f, -Thickness / 2f - OutlineWidth);
        var hoverBottom = Math.Max(Thickness / 2f + OutlineWidth, DigitHeight * DigitScale / 2f);
        _hoverBaseWidth = Length + OutlineWidth * 2f;
        _hover = new Control
        {
            Name = "StrifeRingGaugeHover",
            Position = new Vector2(-Length / 2f - OutlineWidth, hoverTop),
            Size = new Vector2(_hoverBaseWidth, hoverBottom - hoverTop),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _root.AddChild(_hover);
        HookHoverTip(_hover);

        node.Visuals.AddChild(_root);
    }

    public static void Attach(NCreature node)
    {
        if (node.Entity is not { IsPlayer: true } || !GodotObject.IsInstanceValid(node.Visuals)) return;
        var gauge = new RingGauge(node, new Rect2(node.Visuals.Bounds.Position, node.Visuals.Bounds.Size));

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += gauge.Poll;
        gauge._root.AddChild(timer);

        var tree = node.GetTree();
        tree.ProcessFrame += gauge.Animate;
        gauge._root.TreeExiting += () => tree.ProcessFrame -= gauge.Animate;
        gauge.Poll();
    }

    private void Poll()
    {
        if (!GodotObject.IsInstanceValid(_node) || !GodotObject.IsInstanceValid(_root)) return;
        var rings = CombatManager.Instance.IsInProgress && _creature.IsAlive ? Rings.Get(_creature) : 0;
        // Hidden for the whole finale (FinaleUi)
        var shown = !FinaleUi.Active && CombatManager.Instance.IsInProgress && _creature.IsAlive && _node.IsInteractable
            && (rings > 0 || SuperForm.Has(_creature.Player));
        _root.Visible = shown;
        if (!shown) return;

        var protecting = Rings.IsProtecting(_creature);
        var forecast = protecting ? ForecastPrevented(_creature, rings) : 0;
        var state = (rings, forecast, protecting);
        if (_last == state) return;
        _last = state;

        _rings = rings;
        // The part of the fill the forecast takes, from its end, on the same scale (all of it when the Rings would run out)
        _forecast = Math.Min(rings, forecast);
        _scale = Math.Max(MinScale, rings);
        _protecting = protecting;
        var numberWidth = _digits != null ? rings.ToString().Length * DigitWidth * DigitScale : 0f;
        if (_label != null)
        {
            _label.Text = rings.ToString();
            numberWidth = _label.GetMinimumSize().X;
        }
        _hover.Size = _hover.Size with { X = _hoverBaseWidth + NumberGap + numberWidth };
        _canvas.QueueRedraw();
    }

    /// <summary>
    /// The Rings the enemies' attack intents would use up if they all hit this creature this turn: hit by hit, after its
    /// Block, each hit's unblocked damage is prevented by the Rings left (<see cref="Rings.ModifyHpLostAfterOsty"/>).
    /// Read-only: intents' damage previews only.
    /// </summary>
    private static int ForecastPrevented(Creature creature, int rings)
    {
        if (rings <= 0 || creature.CombatState is not { } combat) return 0;
        var left = rings;
        var block = creature.Block;
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive || enemy.Monster is not { } monster) continue;
            foreach (var intent in monster.NextMove.Intents.OfType<AttackIntent>())
            {
                if (intent.DamageCalc == null) continue;
                var damage = SingleDamage(intent, creature, enemy);
                for (var hit = 0; hit < Math.Max(1, intent.Repeats); hit++)
                {
                    var unblocked = Math.Max(0, damage - block);
                    block = Math.Max(0, block - damage);
                    left -= Math.Min(left, unblocked);
                    if (left <= 0) return rings;
                }
            }
        }
        return rings - left;
    }

    /// <summary>
    /// One hit of the intent against this creature. Like <see cref="AttackIntent.GetSingleDamage"/>, but with this creature
    /// as the target (that one always uses the local player, which is wrong for a teammate's gauge).
    /// </summary>
    private static int SingleDamage(AttackIntent intent, Creature target, Creature dealer)
    {
        var damage = intent.DamageCalc!();
        if (target.Player is { } player)
            damage = Hook.ModifyDamage(player.RunState, target.CombatState, target, dealer, damage, ValueProp.Move, null,
                null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
        return Math.Max(0, (int)damage);
    }

    private void Animate()
    {
        // Only the pulsing forecast needs redrawing every frame
        if (_forecast > 0 && GodotObject.IsInstanceValid(_canvas) && _root.Visible) _canvas.QueueRedraw();
    }

    private static float Now => Time.GetTicksMsec() / 1000f;

    private static float X(float ratio) => -Length / 2f + Length * ratio;

    private static Rect2 Bar(float from, float to, float top, float height) =>
        new(X(from), top, X(to) - X(from), height);

    private void Draw()
    {
        DrawNumber();

        var top = -Thickness / 2f;
        _canvas.DrawRect(new Rect2(-Length / 2f - OutlineWidth, top - OutlineWidth, Length + OutlineWidth * 2f,
            Thickness + OutlineWidth * 2f), Outline);
        _canvas.DrawRect(Bar(0f, 1f, top, Thickness), Track);

        if (_rings > 0)
        {
            var ratio = _rings / (float)_scale;
            _canvas.DrawRect(Bar(0f, ratio, top, Thickness), _protecting ? Fill : OffFill);
            // A lighter streak along the top edge, like the EP gauge's
            _canvas.DrawRect(Bar(0f, ratio, top + Thickness * 0.12f, Thickness * 0.3f), _protecting ? FillHighlight : OffHighlight);

            if (_forecast > 0)
            {
                var pulse = 0.5f - 0.5f * Mathf.Cos(Now * Mathf.Tau / ForecastPeriod);
                _canvas.DrawRect(Bar((_rings - _forecast) / (float)_scale, ratio, top, Thickness), Forecast with { A = pulse });
            }
        }

        // Hidden when there would be too many of them to read (they'd just blacken the bar)
        var dividers = (_scale - 1) / DividerStep;
        if (dividers > MaxDividers) return;
        for (var rings = DividerStep; rings < _scale; rings += DividerStep)
        {
            var x = X(rings / (float)_scale);
            _canvas.DrawLine(new Vector2(x, top), new Vector2(x, top + Thickness), Divider, 2f, true);
        }
    }

    /// <summary>The count right of the gauge, vertically centred on it, one atlas cell per digit.</summary>
    private void DrawNumber()
    {
        if (_digits == null) return;
        var x = Length / 2f + OutlineWidth + NumberGap;
        var y = -DigitHeight * DigitScale / 2f;
        foreach (var digit in _rings.ToString())
        {
            _canvas.DrawTextureRectRegion(_digits,
                new Rect2(x, y, DigitWidth * DigitScale, DigitHeight * DigitScale),
                new Rect2((digit - '0') * DigitWidth, 0, DigitWidth, DigitHeight));
            x += DigitWidth * DigitScale;
        }
    }

    /// <remarks>Nothing touches the hover tips while the control is leaving the tree (see the EP gauge's HookHoverTip).</remarks>
    private void HookHoverTip(Control owner)
    {
        bool Leaving() => !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree() || owner.IsQueuedForDeletion();

        owner.MouseEntered += () =>
        {
            if (Leaving() || _creature.GetPower<Rings>() is not { } rings) return;
            NHoverTipSet.CreateAndShow(owner, rings.CreateGaugeHoverTip())
                ?.SetGlobalPosition(owner.GlobalPosition + new Vector2(owner.Size.X + 12f, 0f));
        };
        owner.MouseExited += () =>
        {
            if (!Leaving()) NHoverTipSet.Remove(owner);
        };
        owner.TreeExiting += () => Callable.From(() => NHoverTipSet.Remove(owner)).CallDeferred();
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class RingGaugePatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (__instance.Entity is not { IsPlayer: true } || __instance.Visuals == null) return;
        if (__instance.Visuals.IsNodeReady())
        {
            RingGauge.Attach(__instance);
            return;
        }
        __instance.Visuals.Connect(Node.SignalName.Ready, Callable.From(() => RingGauge.Attach(__instance)),
            (uint)GodotObject.ConnectFlags.OneShot);
    }
}
