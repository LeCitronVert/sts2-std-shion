using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using Random = ShionTheBruiser.ShionTheBruiserCode.Powers.Random;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Slal's Random, shown above the energy counter (like Shion's Crit Hit Rate, <see cref="CritIndicatorPatch"/>) instead
/// of in the buff row: the Random icon and the current Random (1 to 10). Visible while the player has Random.
/// Sits above the Crit indicator when both are shown. Hovering it shows Random's tip. Polled, visual only.
/// </summary>
[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter._Ready))]
public static class RandomIndicatorPatch
{
    private const string NodeName = "DreamersRandomIndicator";
    private const string CritNodeName = "CritIndicator";
    private const float IconSize = 44f;
    private const float VerticalGap = 6f;
    private const float PollInterval = 0.1f;

    private static readonly AccessTools.FieldRef<NEnergyCounter, Player> PlayerRef =
        AccessTools.FieldRefAccess<NEnergyCounter, Player>("_player");

    [HarmonyPostfix]
    public static void Postfix(NEnergyCounter __instance)
    {
        if (TestMode.IsOn) return;
        var player = PlayerRef(__instance);
        if (player == null) return;
        if (__instance.GetNodeOrNull<MegaLabel>("Label") is not { } energyLabel) return;

        var box = new HBoxContainer { Name = NodeName, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        box.AddThemeConstantOverride("separation", 2);
        var iconPath = "random.png".PowerImagePath();
        box.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Exists(iconPath) ? GD.Load<Texture2D>(iconPath) : null,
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

        var last = -1;
        void Poll()
        {
            if (!GodotObject.IsInstanceValid(box) || !GodotObject.IsInstanceValid(label)) return;
            var random = CombatManager.Instance.IsInProgress ? player.Creature.GetPower<Random>() : null;
            box.Visible = random != null;
            if (random == null) return;

            var amount = random.GetCurrentAmount();
            if (amount != last)
            {
                var popped = last >= 0;
                last = amount;
                label.SetTextAutoSize(amount.ToString());
                if (popped)
                {
                    // Small pop whenever it changes
                    label.PivotOffset = label.Size * 0.5f;
                    label.Scale = Vector2.One * 1.3f;
                    label.CreateTween().TweenProperty(label, "scale", Vector2.One, 0.2f)
                        .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                }
            }

            // Centered above the energy counter, above the Crit indicator when it's shown
            var top = 0f;
            if (__instance.GetNodeOrNull<Control>(CritNodeName) is { Visible: true } crit) top = crit.Position.Y;
            box.Position = new Vector2((__instance.Size.X - box.Size.X) * 0.5f, top - box.Size.Y - VerticalGap);
        }

        box.MouseEntered += () =>
        {
            if (player.Creature.GetPower<Random>() is not { } random) return;
            NHoverTipSet.CreateAndShow(box, random.CreateIndicatorHoverTip())
                ?.SetGlobalPosition(box.GlobalPosition + new Vector2(-70f, -200f));
        };
        box.MouseExited += () => NHoverTipSet.Remove(box);

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        box.AddChild(timer);
        Poll();
    }
}

/// <summary>
/// Flashback, shown on a light bulb above the local player's Discard Pile (with the number of Flashback written on it)
/// instead of in the buff row. The bulbs floating over Slal stay. Visible while the player has Flashback; sits above
/// the Grey challenge's indicator when both are shown. Hovering it shows Flashback's tip, clicking it the cards Flashback
/// can play (<see cref="FlashbackCardsScreen"/>). Polled, visual only.
/// </summary>
[HarmonyPatch(typeof(NCombatCardPile), nameof(NCombatCardPile.Initialize))]
public static class FlashbackDiscardIndicatorPatch
{
    private const string NodeName = "DreamersFlashbackBulb";
    private const string GreyNodeName = "DreamersGreyChallengeIndicator";
    private const float PollInterval = 0.15f;
    private const float BulbRadius = 26f;
    private const float Gap = 6f;

    private static readonly Color Glass = new(1f, 0.86f, 0.24f);
    private static readonly Color BaseColor = new(0.59f, 0.59f, 0.63f);
    private static readonly Color BaseDark = new(0.37f, 0.37f, 0.41f);

    [HarmonyPostfix]
    public static void Postfix(NCombatCardPile __instance, Player player)
    {
        if (__instance is not NDiscardPileButton || TestMode.IsOn) return;
        Callable.From(() => Attach(__instance, player)).CallDeferred();
    }

    private static void Attach(NCombatCardPile pile, Player player)
    {
        if (!GodotObject.IsInstanceValid(pile)) return;
        pile.GetNodeOrNull(NodeName)?.QueueFree();
        if (pile.GetNodeOrNull<MegaLabel>("CountContainer/Count") is not { } countLabel) return;

        // The bulb is drawn from plain shapes (glow, glass, neck, screw base, highlight); the number sits on the glass
        var r = BulbRadius;
        var size = new Vector2(r * 2.6f, r * 3.4f);
        var root = new Control
        {
            Name = NodeName,
            Visible = false,
            CustomMinimumSize = size,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        var center = new Vector2(size.X * 0.5f, r * 1.3f);
        var bulb = new Node2D { Position = center };
        bulb.AddChild(Circle(r * 1.6f, new Color(Glass, 0.18f)));
        bulb.AddChild(Circle(r * 1.25f, new Color(Glass, 0.3f)));
        bulb.AddChild(Circle(r, Glass));
        bulb.AddChild(new Polygon2D
        {
            Color = Glass,
            Polygon = [new(-r * 0.75f, r * 0.55f), new(r * 0.75f, r * 0.55f), new(r * 0.42f, r * 1.25f), new(-r * 0.42f, r * 1.25f)],
        });
        bulb.AddChild(Rect(new Rect2(-r * 0.42f, r * 1.25f, r * 0.84f, r * 0.6f), BaseColor));
        bulb.AddChild(Rect(new Rect2(-r * 0.42f, r * 1.43f, r * 0.84f, r * 0.08f), BaseDark));
        bulb.AddChild(Rect(new Rect2(-r * 0.42f, r * 1.64f, r * 0.84f, r * 0.08f), BaseDark));
        var highlight = Circle(r * 0.25f, new Color(1f, 1f, 1f, 0.75f));
        highlight.Position = new Vector2(-r * 0.4f, -r * 0.4f);
        bulb.AddChild(highlight);
        root.AddChild(bulb);

        var label = (MegaLabel)countLabel.Duplicate();
        label.UniqueNameInOwner = false;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(label);
        pile.AddChild(root);

        root.MouseEntered += () =>
        {
            if (player.Creature.GetPower<Flashback>() is not { } flashback) return;
            NHoverTipSet.CreateAndShow(root, flashback.CreateIndicatorHoverTip())
                ?.SetGlobalPosition(root.GlobalPosition + new Vector2(-70f, -220f));
        };
        root.MouseExited += () => NHoverTipSet.Remove(root);
        root.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
            root.AcceptEvent();
            NHoverTipSet.Remove(root);
            FlashbackCardsScreen.Open(player);
        };

        var last = -1;
        void Poll()
        {
            if (!GodotObject.IsInstanceValid(root) || !GodotObject.IsInstanceValid(label)) return;
            var amount = CombatManager.Instance.IsInProgress && player.Creature.IsAlive
                ? SlalMechanicsHelper.GetFlashback(player.Creature)
                : 0;
            root.Visible = amount > 0;
            if (amount <= 0)
            {
                last = -1;
                return;
            }

            if (amount != last)
            {
                var popped = last > 0;
                last = amount;
                label.SetTextAutoSize(amount.ToString());
                if (popped)
                {
                    bulb.Scale = Vector2.One * 1.25f;
                    bulb.CreateTween().TweenProperty(bulb, "scale", Vector2.One, 0.25f)
                        .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                }
            }
            // The number centered on the glass
            label.Position = center - label.Size * 0.5f;

            // Centered above the pile, above the Grey challenge's indicator when it's shown
            var top = 0f;
            if (pile.GetNodeOrNull<Control>(GreyNodeName) is { Visible: true } grey) top = grey.Position.Y;
            root.Position = new Vector2((pile.Size.X - size.X) * 0.5f, top - size.Y - Gap);
        }

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        root.AddChild(timer);
        Poll();
    }

    private static Polygon2D Circle(float radius, Color color, int points = 28)
    {
        var polygon = new Vector2[points];
        for (var i = 0; i < points; i++)
        {
            var angle = Mathf.Tau * i / points;
            polygon[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        return new Polygon2D { Color = color, Polygon = polygon };
    }

    private static Polygon2D Rect(Rect2 rect, Color color) => new()
    {
        Color = color,
        Polygon = [rect.Position, new(rect.End.X, rect.Position.Y), rect.End, new(rect.Position.X, rect.End.Y)],
    };
}
