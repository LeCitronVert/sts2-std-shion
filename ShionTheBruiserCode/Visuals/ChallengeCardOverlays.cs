using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Powers;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// The Emerald Challenges' markers on cards (visual only):
/// <list type="bullet">
/// <item>Purple: a dark veil and a big cross over the Attacks that would be parried (<see cref="PurpleEmeraldChallenge.WillParry"/>).</item>
/// <item>Blue: a small blue Chaos Emerald on the corner of the cards that would be Exhausted (<see cref="BlueEmeraldChallenge.WillExhaust"/>).</item>
/// <item>Yellow: a small spinning Ring above the cards that cost more this turn (<see cref="EmeraldChallengeVfx.HasYellowRing"/>).</item>
/// </list>
/// Since 2026-12-14, a timer on each fight's Hand looks up the cards from the piles themselves (your Hand, and every
/// player's Play pile) and gives their nodes the markers they need. Before, each card node got its markers once, when first
/// created, and a single loop kept them up to date for the whole session: a node that missed it, or one failing card, left
/// other cards without markers.
/// Card nodes are pooled, and the pool disconnects the signals of a card and its children, so markers use no signals.
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand._Ready))]
public static class ChallengeCardOverlays
{
    private const float RefreshInterval = 0.05f;

    private static readonly Marker[] Markers =
    [
        new("PurpleParryOverlay", PurpleEmeraldChallenge.WillParry, CreateCross),
        new("BlueExhaustOverlay", BlueEmeraldChallenge.WillExhaust, CreateEmerald),
        new("YellowRingOverlay", EmeraldChallengeVfx.HasYellowRing, CreateRing),
    ];

    [HarmonyPostfix]
    public static void Postfix(NPlayerHand __instance)
    {
        if (TestMode.IsOn) return;
        var timer = new Godot.Timer { Name = "DreamersChallengeOverlays", WaitTime = RefreshInterval, Autostart = true };
        timer.Timeout += Refresh;
        __instance.AddChild(timer);
    }

    private static void Refresh()
    {
        var cards = CardsOnTable();
        foreach (var marker in Markers) marker.Refresh(cards);
    }

    private static List<(NCard Node, CardModel Model)> CardsOnTable()
    {
        var result = new List<(NCard, CardModel)>();
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.DebugOnlyGetState() is not { } state) return result;
        var models = state.Players.SelectMany(p => p.PlayerCombatState?.PlayPile.Cards ?? []);
        if (LocalContext.GetMe(state)?.PlayerCombatState is { } mine) models = mine.Hand.Cards.Concat(models);
        foreach (var model in models.ToList())
        {
            if (NCard.FindOnTable(model) is { } node && GodotObject.IsInstanceValid(node) && node.IsInsideTree()) result.Add((node, model));
        }
        return result;
    }

    /// <summary>One kind of marker: when it shows, and how it's built (in the space of the card's rect).</summary>
    private sealed class Marker(string nodeName, Func<CardModel?, bool> shouldShow, Func<Rect2, Node2D?> create)
    {
        private readonly HashSet<NCard> _shown = [];
        private bool _errorLogged;

        public void Refresh(List<(NCard Node, CardModel Model)> cards)
        {
            var wanted = new HashSet<NCard>();
            foreach (var (node, model) in cards)
            {
                // One failing card must not take the others' markers down
                try
                {
                    if (shouldShow(model) && Show(node)) wanted.Add(node);
                }
                catch (Exception ex)
                {
                    if (!_errorLogged) MainFile.Logger.Error($"{nodeName} on {model.Id}: {ex}");
                    _errorLogged = true;
                }
            }
            foreach (var node in _shown.Where(n => !wanted.Contains(n)).ToList()) Hide(node);
            _shown.UnionWith(wanted);
        }

        private bool Show(NCard node)
        {
            if (node.Body is not { } body || !GodotObject.IsInstanceValid(body)) return false;
            if (node.GetNodeOrNull<Node2D>(nodeName) is not { } overlay)
            {
                var rect = body.Size.X > 1f && body.Size.Y > 1f
                    ? new Rect2(Vector2.Zero, body.Size)
                    : new Rect2(-NCard.defaultSize * 0.5f, NCard.defaultSize);
                if (create(rect) is not { } created) return false;
                overlay = created;
                overlay.Name = nodeName;
                overlay.Visible = false;
                node.AddChild(overlay);
            }
            if (!overlay.Visible)
            {
                overlay.Visible = true;
                node.MoveChild(overlay, node.GetChildCount() - 1);
            }
            // Lined up with the card's body, whatever its animation. A card growing from nothing has no inverse yet.
            var transform = node.GetGlobalTransform();
            if (!Mathf.IsZeroApprox(transform.Determinant())) overlay.Transform = transform.AffineInverse() * body.GetGlobalTransform();
            return true;
        }

        private void Hide(NCard node)
        {
            _shown.Remove(node);
            if (GodotObject.IsInstanceValid(node) && node.GetNodeOrNull<Node2D>(nodeName) is { } overlay) overlay.Visible = false;
        }
    }

    // ── Purple: veil and cross ───────────────────────────────────────────────

    private const float VeilAlpha = 0.2f;
    private static readonly Color CrossColor = new(0.75f, 0.1f, 0.15f, 0.85f);
    private const float CrossWidth = 22f;
    /// <summary>How far the cross stays from the card's edges (fraction of its size).</summary>
    private const float CrossInset = 0.14f;
    private const int CornerRadius = 18;

    private static Node2D CreateCross(Rect2 rect)
    {
        var overlay = new Node2D();
        var veil = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = rect.Position, Size = rect.Size };
        veil.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0f, 0f, 0f, VeilAlpha),
            CornerRadiusTopLeft = CornerRadius, CornerRadiusTopRight = CornerRadius,
            CornerRadiusBottomLeft = CornerRadius, CornerRadiusBottomRight = CornerRadius,
        });
        overlay.AddChild(veil);

        var inset = rect.Size * CrossInset;
        var topLeft = rect.Position + inset;
        var bottomRight = rect.End - inset;
        overlay.AddChild(new Line2D { Points = [topLeft, bottomRight], Width = CrossWidth, DefaultColor = CrossColor, Antialiased = true });
        overlay.AddChild(new Line2D
        {
            Points = [new Vector2(bottomRight.X, topLeft.Y), new Vector2(topLeft.X, bottomRight.Y)],
            Width = CrossWidth, DefaultColor = CrossColor, Antialiased = true,
        });
        return overlay;
    }

    // ── Blue: emerald on the top right corner ────────────────────────────────

    private static readonly string EmeraldPath = "relics/emeralds/emerald_solo_blue.png".ImagePath();
    private const float EmeraldSize = 84f;
    /// <summary>How far the emerald's center sits inside the corner (fraction of its size).</summary>
    private const float CornerInset = 0.15f;

    private static Node2D? CreateEmerald(Rect2 rect)
    {
        if (!ResourceLoader.Exists(EmeraldPath)) return null;
        var texture = GD.Load<Texture2D>(EmeraldPath);
        var overlay = new Node2D();
        const float inset = EmeraldSize * CornerInset;
        overlay.AddChild(new Sprite2D
        {
            Texture = texture,
            Scale = Vector2.One * (EmeraldSize / Math.Max(1, texture.GetWidth())),
            Position = new Vector2(rect.End.X - inset, rect.Position.Y + inset),
        });
        return overlay;
    }

    // ── Yellow: spinning Ring above the card ─────────────────────────────────

    private static readonly string SpinPath = "ui/ring_spin.png".ImagePath();
    private const int SpinFrames = 8;
    private const float FramesPerSecond = 14f;
    private const float RingScale = 3.2f;
    /// <summary>How far above the card's top edge the Ring's center floats.</summary>
    private const float AboveCard = 34f;
    private static SpriteFrames? _spin;

    private static Node2D? CreateRing(Rect2 rect)
    {
        if (LoadSpin() is not { } frames) return null;
        var overlay = new Node2D();
        // Spins by itself
        overlay.AddChild(new AnimatedSprite2D
        {
            SpriteFrames = frames,
            Autoplay = "default",
            Scale = Vector2.One * RingScale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = new Vector2(rect.GetCenter().X, rect.Position.Y - AboveCard),
        });
        return overlay;
    }

    private static SpriteFrames? LoadSpin()
    {
        if (_spin != null) return _spin;
        if (!ResourceLoader.Exists(SpinPath)) return null;
        var sheet = GD.Load<Texture2D>(SpinPath);
        var size = new Vector2(sheet.GetWidth() / (float)SpinFrames, sheet.GetHeight());
        var frames = new SpriteFrames();
        frames.SetAnimationLoop("default", true);
        frames.SetAnimationSpeed("default", FramesPerSecond);
        for (var i = 0; i < SpinFrames; i++)
        {
            frames.AddFrame("default", new AtlasTexture { Atlas = sheet, Region = new Rect2(new Vector2(size.X * i, 0f), size) });
        }
        return _spin = frames;
    }
}
