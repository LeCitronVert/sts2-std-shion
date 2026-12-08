using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// The Emerald Challenges' visual effects:
/// <list type="bullet">
/// <item>Purple: a parried Attack makes the enemy attack with Dragon Roar's shockwave (mirrored), then the player
/// flinches (<see cref="PlayParry"/>, in place of the card's own effect).</item>
/// <item>Green: a small, green, see-through Hunter Killer stands behind each player with the challenge, and bites the air
/// each time it applies its debuff (<see cref="EmeraldChallengeFx"/>).</item>
/// <item>Cyan: a blue light bulb falls on the player before the damage; if they lose HP it squashes them like Funny Gag
/// (<see cref="DropCyanBulb"/>).</item>
/// <item>Yellow: a small spinning Ring above each card it made cost more this turn (<see cref="YellowRingCardOverlayPatch"/>).</item>
/// <item>Blue: the player's low health idle (base game characters have one) and Come What May's sweat, a lot more often
/// (<see cref="EmeraldChallengeFx"/>, <see cref="BlueLowHealthPatch"/>).</item>
/// <item>Red: enemies holding the Red challenge's Ritual get Super Form's aura in red, and Competitive Spirit's 💢 when they
/// gain Strength (<see cref="EmeraldChallengeFx"/>).</item>
/// <item>Grey: the Card Debuff intent icon and "- X" (the damage the Hand would deal now) above the discard pile
/// (<see cref="GreyDiscardIndicatorPatch"/>).</item>
/// </list>
/// Visual only: no RNG from the run, no game state. The waits added to the challenges don't depend on whether anything
/// could be shown, so every client waits the same way.
/// </summary>
public static class EmeraldChallengeVfx
{
    // ── Green ────────────────────────────────────────────────────────────────

    /// <summary>Raised when the Green challenge applies its debuff to a player (its Hunter Killer attacks).</summary>
    public static event Action<Creature>? GreenDebuffApplied;

    public static void PlayGreenDebuff(Creature creature) => GreenDebuffApplied?.Invoke(creature);

    // ── Red ──────────────────────────────────────────────────────────────────

    /// <summary>Enemies given Ritual by the Red challenge (not Cultists and the like).</summary>
    private static readonly ConditionalWeakTable<Creature, object> RedMarks = new();

    /// <summary>Called wherever the Red challenge applies its Ritual (visual marker only).</summary>
    public static void MarkRed(Creature creature) => RedMarks.AddOrUpdate(creature, new object());

    public static bool HasRedChallenge(Creature creature) =>
        creature.IsAlive && RedMarks.TryGetValue(creature, out _) && creature.HasPower<RitualPower>();

    // ── Yellow ───────────────────────────────────────────────────────────────

    /// <summary>Cards the Yellow challenge made cost more, with the round it happened in.</summary>
    private static readonly ConditionalWeakTable<CardModel, StrongBox<int>> YellowMarks = new();

    public static void MarkYellow(CardModel card, int round) => YellowMarks.AddOrUpdate(card, new StrongBox<int>(round));

    /// <summary>Whether that card is in its owner's Hand and costs more this turn because of the Yellow challenge.</summary>
    public static bool HasYellowRing(CardModel? card)
    {
        if (card is not { IsMutable: true } || card.Pile?.Type != PileType.Hand) return false;
        if (card.CombatState is not { } combatState || !CombatManager.Instance.IsInProgress) return false;
        return combatState.CurrentSide == CombatSide.Player
               && YellowMarks.TryGetValue(card, out var round) && round.Value == combatState.RoundNumber;
    }

    // ── Purple ───────────────────────────────────────────────────────────────

    private const float ParryAttackDelay = 0.25f;

    /// <summary>
    /// A parried card's play: the enemy (its target if it holds the challenge, else the first one that does) attacks with
    /// Dragon Roar's shockwave, then the player flinches.
    /// </summary>
    public static async Task PlayParry(CardModel card, CardPlay cardPlay)
    {
        var enemy = cardPlay.Target is { IsEnemy: true, IsAlive: true } target && target.HasPower<PurpleEmeraldChallenge>()
            ? target
            : card.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive && e.HasPower<PurpleEmeraldChallenge>());
        if (enemy != null)
        {
            await CreatureCmd.TriggerAnim(enemy, "Attack", ParryAttackDelay);
            ShionVfx.PlayDragonRoar(enemy);
            await Cmd.CustomScaledWait(0.15f, 0.3f);
        }
        if (card.Owner?.Creature is { IsAlive: true } player) await CreatureCmd.TriggerAnim(player, "Hit", 0f);
    }

    // ── Cyan ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// The blue light bulb falls on the player's head; waits until it lands. Pass the result to <see cref="SquashUnder"/>
    /// once the damage is known.
    /// </summary>
    public static async Task<Node2D?> DropCyanBulb(Creature creature)
    {
        Node2D? bulb = null;
        try { bulb = SlalVfx.SpawnFallingGag(creature, SlalVfx.Gag.LightBulb, squashOnLand: false); }
        catch (Exception ex) { MainFile.Logger.Error($"Cyan bulb: {ex}"); }
        await Cmd.Wait(SlalVfx.GagFallTime);
        return bulb;
    }

    /// <summary>The bulb's target is squashed, and stays a bit flatter (Funny Gag's flattening, which it builds on).</summary>
    public static void SquashUnder(Node2D? bulb) => SlalVfx.SquashUnder(bulb);
}

/// <summary>
/// Per-creature challenge visuals, polled (<see cref="PollInterval"/>):
/// <list type="bullet">
/// <item>Green (players): the ghost Hunter Killer behind them.</item>
/// <item>Blue (players): sweat drops and the switch to / from the low health idle.</item>
/// <item>Red (enemies): Super Form's aura, glow and rising particles in red; 💢 on each Strength gain.</item>
/// </list>
/// </summary>
public sealed class EmeraldChallengeFx
{
    private static string FxScene(string name) => Path.Join(MainFile.ResPath, "scenes", "fx", name + ".tscn");

    private const float PollInterval = 0.1f;
    private const float FadeTime = 0.35f;

    // Green
    private static readonly Color HunterTint = new(0.35f, 1f, 0.45f, 0.5f);
    /// <summary>The Hunter Killer's height, as a fraction of the player's.</summary>
    private const float HunterHeight = 0.6f;

    // Blue: Come What May's sweat at this many stacks (its fastest)
    private const int BlueSweatStacks = 6;

    // Red
    private static readonly Color RedFlame = new(1f, 0.12f, 0.05f);
    private static readonly Color RedFlameCore = new(1f, 0.45f, 0.3f);
    private static readonly Color RedHalo = new(1f, 0.2f, 0.12f);
    private static readonly Color RedLight = new(1f, 0.3f, 0.25f);
    private static readonly Color RedParticles = new(1f, 0.2f, 0.15f);

    private readonly NCreature _node;
    private readonly Creature _creature;
    private readonly Rect2 _bounds;

    private NCreatureVisuals? _hunter;
    private bool _hunterOn;
    private Tween? _hunterTween;

    private Node2D? _sweat;
    private bool _lowHealth;

    private readonly SuperFormAura? _redAura;
    private SuperFormGlow? _redGlow;
    private Node2D? _redParticles;
    private bool? _redOn;
    private decimal? _strength;

    private EmeraldChallengeFx(NCreature node)
    {
        _node = node;
        _creature = node.Entity;
        _bounds = new Rect2(node.Visuals.Bounds.Position, node.Visuals.Bounds.Size);
        if (_creature.IsEnemy) _redAura = new SuperFormAura(node, _bounds, RedFlame, RedFlameCore);
    }

    public static void Attach(NCreature node)
    {
        if (TestMode.IsOn || node.Entity == null || node.Visuals == null) return;
        var fx = new EmeraldChallengeFx(node);
        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += () => Safely(fx.Poll);
        node.AddChild(timer);

        void OnGreen(Creature creature)
        {
            if (creature == fx._creature) Safely(fx.HunterAttack);
        }
        EmeraldChallengeVfx.GreenDebuffApplied += OnGreen;
        node.TreeExiting += () =>
        {
            EmeraldChallengeVfx.GreenDebuffApplied -= OnGreen;
            fx._redAura?.SetActive(false, instant: true);
        };
        Safely(fx.Poll);
    }

    private static void Safely(Action action)
    {
        try { action(); }
        catch (Exception ex) { MainFile.Logger.Error($"Emerald challenge visuals: {ex}"); }
    }

    private void Poll()
    {
        if (!GodotObject.IsInstanceValid(_node) || !GodotObject.IsInstanceValid(_node.Visuals)) return;
        var alive = _creature.IsAlive && CombatManager.Instance.IsInProgress;
        if (_creature.IsPlayer)
        {
            SetHunter(alive && _creature.HasPower<GreenEmeraldChallenge>());
            SetBlue(alive && _creature.HasPower<BlueEmeraldChallenge>());
        }
        else
        {
            PollRed(alive && EmeraldChallengeVfx.HasRedChallenge(_creature));
        }
    }

    // ── Green ────────────────────────────────────────────────────────────────

    private void SetHunter(bool on)
    {
        if (on == _hunterOn) return;
        if (on && !SpawnHunter()) return;
        _hunterOn = on;
        if (_hunter == null || !GodotObject.IsInstanceValid(_hunter)) return;
        _hunterTween?.Kill();
        if (on) _hunter.Visible = true;
        _hunterTween = _hunter.CreateTween();
        _hunterTween.TweenProperty(_hunter, "modulate:a", on ? HunterTint.A : 0f, FadeTime);
        if (!on)
        {
            var hunter = _hunter;
            _hunterTween.TweenCallback(Callable.From(() => hunter.Visible = false));
        }
    }

    /// <summary>Behind the player (on their left, drawn behind them), facing the enemies, at their feet.</summary>
    private bool SpawnHunter()
    {
        if (_hunter != null && GodotObject.IsInstanceValid(_hunter)) return true;
        var visuals = _node.Visuals;
        var hunter = ModelDb.Monster<HunterKiller>().CreateVisuals();
        hunter.Name = "GreenChallengeHunterKiller";
        visuals.AddChild(hunter);
        visuals.MoveChild(hunter, 0);
        hunter.Bounds.MouseFilter = Control.MouseFilterEnum.Ignore;
        hunter.Modulate = new Color(HunterTint, 0f);

        var height = hunter.Bounds.Size.Y > 1f ? hunter.Bounds.Size.Y : 300f;
        var width = hunter.Bounds.Size.X > 1f ? hunter.Bounds.Size.X : 300f;
        var scale = HunterHeight * _bounds.Size.Y / height;
        // Monsters face left: flipped to face right like the players
        hunter.Scale = new Vector2(-scale, scale);
        // The visuals' origin is at the feet
        hunter.Position = new Vector2(_bounds.Position.X - width * scale * 0.15f, _bounds.End.Y);
        if (hunter.SpineBody is { } spine) spine.GetAnimationState().SetAnimation("idle_loop");
        _hunter = hunter;
        return true;
    }

    private void HunterAttack()
    {
        if (!_hunterOn || _hunter == null || !GodotObject.IsInstanceValid(_hunter)) return;
        if (_hunter.SpineBody is not { } spine) return;
        var state = spine.GetAnimationState();
        state.SetAnimation("attack", false);
        state.AddAnimation("idle_loop");
    }

    // ── Blue ─────────────────────────────────────────────────────────────────

    private void SetBlue(bool on)
    {
        if (_sweat == null && on)
        {
            _sweat = GD.Load<PackedScene>(FxScene("tears")).Instantiate<Node2D>();
            _node.Visuals.AddChild(_sweat);
            var head = ShionVfx.HeadTop(_bounds, true);
            var y = _bounds.Position.Y + _bounds.Size.Y * 0.18f;
            var gap = _bounds.Size.X * 0.14f;
            _sweat.Call("set_head", new Vector2(head.X - gap, y), new Vector2(head.X + gap, y));
            _sweat.Call("set_stacks", BlueSweatStacks);
        }
        if (_sweat != null && GodotObject.IsInstanceValid(_sweat)) _sweat.Call("set_active", on);

        // The low health idle (BlueLowHealthPatch) only shows from the next Idle
        if (on == _lowHealth) return;
        _lowHealth = on;
        if (_creature.IsAlive && _node.HasSpineAnimation) _node.SetAnimationTrigger("Idle");
    }

    // ── Red ──────────────────────────────────────────────────────────────────

    private void PollRed(bool on)
    {
        // Every poll: the game refuses to spawn the flames while the creature isn't interactable, so it retries
        _redAura?.SetActive(on);

        if (on != _redOn)
        {
            _redOn = on;
            if (_redGlow == null && on)
            {
                _redGlow = SuperFormGlow.Create(_node.Visuals, _bounds, _node.GetCanvasLayerNode()?.Layer ?? 0, RedHalo, RedLight);
            }
            _redGlow?.SetActive(on);
            if (_redParticles == null && on)
            {
                _redParticles = GD.Load<PackedScene>(FxScene("rising_particles")).Instantiate<Node2D>();
                _node.Visuals.AddChild(_redParticles);
                _redParticles.Call("set_color", RedParticles);
                _redParticles.Call("set_area", _bounds);
            }
            if (_redParticles != null && GodotObject.IsInstanceValid(_redParticles)) _redParticles.Call("set_active", on);
        }

        var strength = _creature.GetPowerAmount<StrengthPower>();
        if (on && _strength is { } previous && strength > previous) ShionVfx.PlayAngerMark(_creature);
        _strength = strength;
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class EmeraldChallengeFxPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (NCombatRoom.Instance == null || __instance.Entity == null || __instance.Visuals == null) return;
        if (__instance.Visuals.IsNodeReady())
        {
            EmeraldChallengeFx.Attach(__instance);
            return;
        }
        __instance.Visuals.Connect(Node.SignalName.Ready, Callable.From(() => EmeraldChallengeFx.Attach(__instance)),
            (uint)GodotObject.ConnectFlags.OneShot);
    }
}

/// <summary>
/// Blue challenge: players holding it use their low health idle (base game characters' low_health_loop), whatever their HP.
/// CharacterModel.IsLowHealth is read by the animator each time it picks an idle, so the wrapped check holds.
/// </summary>
[HarmonyPatch(typeof(CharacterModel), "IsLowHealth", MethodType.Getter)]
public static class BlueLowHealthPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref Func<Creature, bool> __result)
    {
        var original = __result;
        __result = creature => original(creature) || (creature.IsAlive && creature.HasPower<BlueEmeraldChallenge>());
    }
}

/// <summary>
/// Yellow challenge: a small spinning Ring (images/ui/ring_spin.png) above the cards it made cost more this turn
/// (<see cref="EmeraldChallengeVfx.HasYellowRing"/>). Same no-signal approach as <see cref="PurpleParryCardOverlayPatch"/>
/// (card nodes are pooled): plain nodes, one tree-wide per-frame loop; the Ring spins by itself (AnimatedSprite2D).
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard._Ready))]
public static class YellowRingCardOverlayPatch
{
    private static readonly string SpinPath = "ui/ring_spin.png".ImagePath();
    private const int Frames = 8;
    private const float FramesPerSecond = 14f;
    private const float RingScale = 3.2f;
    /// <summary>How far above the card's top edge the Ring's center floats.</summary>
    private const float AboveCard = 34f;
    private const int CheckEveryFrames = 4;
    private const string OverlayName = "YellowRingOverlay";

    private static readonly List<(WeakReference<NCard> Card, WeakReference<Node2D> Overlay)> Overlays = [];
    private static SpriteFrames? _frames;
    private static SceneTree? _tree;
    private static int _frame;

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        if (TestMode.IsOn || __instance.Body is not { } body || !GodotObject.IsInstanceValid(body)) return;
        if (__instance.GetNodeOrNull(OverlayName) != null || LoadFrames() is not { } frames) return;
        var overlay = CreateOverlay(body, frames);
        __instance.AddChild(overlay);
        Overlays.Add((new WeakReference<NCard>(__instance), new WeakReference<Node2D>(overlay)));

        if (_tree == null && __instance.GetTree() is { } tree)
        {
            _tree = tree;
            tree.ProcessFrame += Tick;
        }
    }

    private static SpriteFrames? LoadFrames()
    {
        if (_frames != null) return _frames;
        if (!ResourceLoader.Exists(SpinPath)) return null;
        var sheet = GD.Load<Texture2D>(SpinPath);
        var size = new Vector2(sheet.GetWidth() / (float)Frames, sheet.GetHeight());
        var frames = new SpriteFrames();
        frames.SetAnimationLoop("default", true);
        frames.SetAnimationSpeed("default", FramesPerSecond);
        for (var i = 0; i < Frames; i++)
        {
            frames.AddFrame("default", new AtlasTexture { Atlas = sheet, Region = new Rect2(new Vector2(size.X * i, 0f), size) });
        }
        return _frames = frames;
    }

    private static void Tick()
    {
        if (++_frame % CheckEveryFrames != 0) return;
        for (var i = Overlays.Count - 1; i >= 0; i--)
        {
            var (cardRef, overlayRef) = Overlays[i];
            if (!cardRef.TryGetTarget(out var card) || !overlayRef.TryGetTarget(out var overlay)
                || !GodotObject.IsInstanceValid(card) || !GodotObject.IsInstanceValid(overlay))
            {
                Overlays.RemoveAt(i);
                continue;
            }
            if (!card.IsInsideTree())
            {
                overlay.Visible = false;
                continue;
            }
            var show = false;
            try { show = EmeraldChallengeVfx.HasYellowRing(card.Model); }
            catch (Exception) { /* a card mid-transition (no owner / combat yet): no Ring */ }
            if (show != overlay.Visible)
            {
                overlay.Visible = show;
                if (overlay.GetNodeOrNull<AnimatedSprite2D>("Ring") is { } ring)
                {
                    if (show) ring.Play();
                    else ring.Stop();
                }
                if (show && overlay.GetParent() is { } parent) parent.MoveChild(overlay, parent.GetChildCount() - 1);
            }
            if (!show || card.Body is not { } body || !GodotObject.IsInstanceValid(body)) continue;
            overlay.Transform = card.GetGlobalTransform().AffineInverse() * body.GetGlobalTransform();
        }
    }

    /// <summary>The Ring, in the body's space: centered above the body's rect (or the card's default size centered).</summary>
    private static Node2D CreateOverlay(Control body, SpriteFrames frames)
    {
        var rect = body.Size.X > 1f && body.Size.Y > 1f
            ? new Rect2(Vector2.Zero, body.Size)
            : new Rect2(-NCard.defaultSize * 0.5f, NCard.defaultSize);
        var overlay = new Node2D { Name = OverlayName, Visible = false };
        overlay.AddChild(new AnimatedSprite2D
        {
            Name = "Ring",
            SpriteFrames = frames,
            Scale = Vector2.One * RingScale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = new Vector2(rect.GetCenter().X, rect.Position.Y - AboveCard),
        });
        return overlay;
    }
}

/// <summary>
/// Grey challenge: above the local player's discard pile, the Card Debuff intent icon and "- X", X being the damage
/// the challenge would deal with the current Hand (<see cref="GreyEmeraldChallenge.PendingDamage"/>). Polled.
/// </summary>
[HarmonyPatch(typeof(NCombatCardPile), nameof(NCombatCardPile.Initialize))]
public static class GreyDiscardIndicatorPatch
{
    private const string NodeName = "DreamersGreyChallengeIndicator";
    private const string IntentIconPath = "atlases/intent_atlas.sprites/intent_card_debuff.tres";
    private const float PollInterval = 0.15f;
    private const float IconSize = 56f;
    private const float Gap = 6f;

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

        var box = new HBoxContainer { Name = NodeName, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        box.AddThemeConstantOverride("separation", 4);
        var iconPath = ImageHelper.GetImagePath(IntentIconPath);
        box.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Exists(iconPath) ? GD.Load<Texture2D>(iconPath) : null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var label = (MegaLabel)countLabel.Duplicate();
        label.UniqueNameInOwner = false;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        box.AddChild(label);
        pile.AddChild(box);

        var last = -1;
        void Poll()
        {
            if (!GodotObject.IsInstanceValid(box) || !GodotObject.IsInstanceValid(label)) return;
            var challenge = CombatManager.Instance.IsInProgress && player.Creature.IsAlive
                ? player.Creature.GetPower<GreyEmeraldChallenge>()
                : null;
            box.Visible = challenge != null;
            if (challenge == null) return;
            var damage = challenge.PendingDamage;
            if (damage != last)
            {
                last = damage;
                label.SetTextAutoSize($"- {damage}");
            }
            // Centered above the pile
            box.Position = new Vector2((pile.Size.X - box.Size.X) * 0.5f, -box.Size.Y - Gap);
        }

        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += Poll;
        box.AddChild(timer);
        Poll();
    }
}

/// <summary>
/// Blue challenge: a small blue Chaos Emerald on the top right corner of the cards in Hand that will be Exhausted if
/// played now (<see cref="BlueEmeraldChallenge.WillExhaust"/>). Same no-signal approach as
/// <see cref="PurpleParryCardOverlayPatch"/> (card nodes are pooled): plain nodes, one tree-wide per-frame loop.
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard._Ready))]
public static class BlueExhaustCardOverlayPatch
{
    private static readonly string EmeraldPath = "relics/emeralds/emerald_solo_blue.png".ImagePath();
    private const float EmeraldSize = 84f;
    /// <summary>How far the emerald's center sits inside the corner (fraction of its size).</summary>
    private const float CornerInset = 0.15f;
    private const int CheckEveryFrames = 4;
    private const string OverlayName = "BlueExhaustOverlay";

    private static readonly List<(WeakReference<NCard> Card, WeakReference<Node2D> Overlay)> Overlays = [];
    private static Texture2D? _texture;
    private static SceneTree? _tree;
    private static int _frame;

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        if (TestMode.IsOn || __instance.Body is not { } body || !GodotObject.IsInstanceValid(body)) return;
        if (__instance.GetNodeOrNull(OverlayName) != null || LoadTexture() is not { } texture) return;
        var overlay = CreateOverlay(body, texture);
        __instance.AddChild(overlay);
        Overlays.Add((new WeakReference<NCard>(__instance), new WeakReference<Node2D>(overlay)));

        if (_tree == null && __instance.GetTree() is { } tree)
        {
            _tree = tree;
            tree.ProcessFrame += Tick;
        }
    }

    private static Texture2D? LoadTexture()
    {
        if (_texture != null) return _texture;
        return ResourceLoader.Exists(EmeraldPath) ? _texture = GD.Load<Texture2D>(EmeraldPath) : null;
    }

    private static void Tick()
    {
        if (++_frame % CheckEveryFrames != 0) return;
        for (var i = Overlays.Count - 1; i >= 0; i--)
        {
            var (cardRef, overlayRef) = Overlays[i];
            if (!cardRef.TryGetTarget(out var card) || !overlayRef.TryGetTarget(out var overlay)
                || !GodotObject.IsInstanceValid(card) || !GodotObject.IsInstanceValid(overlay))
            {
                Overlays.RemoveAt(i);
                continue;
            }
            if (!card.IsInsideTree())
            {
                overlay.Visible = false;
                continue;
            }
            var show = false;
            try { show = BlueEmeraldChallenge.WillExhaust(card.Model); }
            catch (Exception) { /* a card mid-transition (no owner / combat yet): no emerald */ }
            if (show != overlay.Visible)
            {
                overlay.Visible = show;
                if (show && overlay.GetParent() is { } parent) parent.MoveChild(overlay, parent.GetChildCount() - 1);
            }
            if (!show || card.Body is not { } body || !GodotObject.IsInstanceValid(body)) continue;
            overlay.Transform = card.GetGlobalTransform().AffineInverse() * body.GetGlobalTransform();
        }
    }

    /// <summary>The emerald, in the body's space: on the top right corner of the body's rect (or the card's default size centered).</summary>
    private static Node2D CreateOverlay(Control body, Texture2D texture)
    {
        var rect = body.Size.X > 1f && body.Size.Y > 1f
            ? new Rect2(Vector2.Zero, body.Size)
            : new Rect2(-NCard.defaultSize * 0.5f, NCard.defaultSize);
        var overlay = new Node2D { Name = OverlayName, Visible = false };
        var inset = EmeraldSize * CornerInset;
        overlay.AddChild(new Sprite2D
        {
            Texture = texture,
            Scale = Vector2.One * (EmeraldSize / Math.Max(1, texture.GetWidth())),
            Position = new Vector2(rect.End.X - inset, rect.Position.Y + inset),
        });
        return overlay;
    }
}
