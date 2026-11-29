using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// The Valkyrs coming when a Request resolves (<see cref="FryMechanicsHelper.ResolveRequestEffect"/>):
/// <list type="bullet">
/// <item>Attack: Red or Yellow appear left of the enemies and fly above them, then the attack triggers.</item>
/// <item>Block: Green or White appear behind the player, who shines in their colour, then the Block triggers.</item>
/// <item>Debuff: Noire appears in front of the enemies, who get a black light and shake, then the effect triggers.</item>
/// <item>Support (draw, Energy, buffs): Violet or Blue appear behind the player, who shines in their colour.</item>
/// </list>
/// They appear and leave with an "instant transmission" flash. 20% of the time, one of their exchanges with the player
/// plays (only with Seels and Shion for now: combat_messages VALKYR.*).
/// Which Valkyr comes and whether they talk is rolled on the shared Niche RNG, the same 3 rolls every time, so every
/// client sees the same thing. Everything else is visual only.
/// </summary>
public static class ValkyrVisuals
{
    public enum Valkyr
    {
        Red,
        Yellow,
        Green,
        White,
        Noire,
        Violet,
        Blue,
    }

    private const float DialogueChance = 0.2f;
    private const float PixelScale = 3f;
    private const string Table = "combat_messages";

    /// <summary>
    /// One Valkyr who came for one Request resolution (Leave sends them off). Returned per arrival rather than kept per
    /// player, so nested resolutions (Scotty Time decreasing Requests to 0 inside its own effect) each send off their own.
    /// </summary>
    public sealed record Visit(Node2D Node, Valkyr Who, double LeaveNotBefore);

    public static void Init()
    {
        // Nothing to subscribe to yet: kept for symmetry with the other visual listeners
    }

    /// <summary>
    /// Rolls the Valkyr (and whether they talk), plays their arrival and waits for it before the effect triggers.
    /// Always awaited, at the same point on every client.
    /// </summary>
    public static async Task<Visit?> Arrive(Creature owner, RequestPreview preview)
    {
        // Always the same three rolls, whatever the language, settings or speaker: the shared RNG stays in sync
        var rng = owner.Player?.RunState.Rng.Niche;
        var pick = rng?.NextInt(2) ?? 0;
        var talks = (rng?.NextFloat() ?? 1f) < DialogueChance;
        var lineRoll = rng?.NextInt(0, 10000) ?? 0;

        if (TestMode.IsOn || NCombatRoom.Instance is null) return null;

        var who = Choose(preview.Kind, pick);
        var dialogueEnd = 0d;
        Visit? visit = null;
        try
        {
            var node = PlayArrival(owner, who, preview.Kind);
            if (node != null && talks) dialogueEnd = PlayDialogue(owner, who, node, lineRoll);
            if (node != null) visit = new Visit(node, who, Now + dialogueEnd);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Valkyr visuals failed: {e}");
        }
        await Cmd.CustomScaledWait(0.3f, 0.65f);
        return visit;
    }

    /// <summary>After the effect: the Valkyr leaves (once their lines are said).</summary>
    public static void Leave(Visit? visit)
    {
        if (visit is null || !GodotObject.IsInstanceValid(visit.Node) || !visit.Node.IsInsideTree()) return;
        var node = visit.Node;
        var delay = Math.Max(0.45, visit.LeaveNotBefore - Now);
        node.GetTree().CreateTimer(delay).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(node)) Teleport(node, visit.Who, appearing: false);
        };
    }

    private static double Now => Time.GetTicksMsec() / 1000.0;

    private static Valkyr Choose(RequestKind kind, int pick) => kind switch
    {
        RequestKind.Attack => pick == 0 ? Valkyr.Red : Valkyr.Yellow,
        RequestKind.Block => pick == 0 ? Valkyr.Green : Valkyr.White,
        RequestKind.Debuff => Valkyr.Noire,
        _ => pick == 0 ? Valkyr.Violet : Valkyr.Blue,
    };

    public static Color ColorOf(Valkyr who) => who switch
    {
        Valkyr.Red => new Color(1f, 0.25f, 0.25f),
        Valkyr.Yellow => new Color(1f, 0.85f, 0.2f),
        Valkyr.Green => new Color(0.3f, 1f, 0.4f),
        Valkyr.White => new Color(0.95f, 0.95f, 1f),
        Valkyr.Noire => new Color(0.35f, 0.15f, 0.5f),
        Valkyr.Violet => new Color(0.75f, 0.4f, 1f),
        _ => new Color(0.3f, 0.6f, 1f),
    };

    private static VfxColor BubbleColorOf(Valkyr who) => who switch
    {
        Valkyr.Red => VfxColor.Red,
        Valkyr.Yellow => VfxColor.Gold,
        Valkyr.Green => VfxColor.Green,
        Valkyr.White => VfxColor.White,
        Valkyr.Noire => VfxColor.Black,
        Valkyr.Violet => VfxColor.Purple,
        _ => VfxColor.Blue,
    };

    private static string ImagePath(Valkyr who) =>
        Path.Join(MainFile.ResPath, "images", "valkyrs", who.ToString().ToLowerInvariant() + ".png");

    // ── Arrival ──────────────────────────────────────────────────────────────

    private static Rect2? GlobalBounds(Creature creature)
    {
        var visuals = creature.GetCreatureNode()?.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals)) return null;
        return visuals.Bounds.GetGlobalRect();
    }

    private static Rect2? EnemiesBounds(Creature owner)
    {
        var rects = owner.CombatState?.Enemies.Where(e => e.IsAlive).Select(GlobalBounds).OfType<Rect2>().ToList();
        if (rects is not { Count: > 0 }) return null;
        return rects.Aggregate((a, b) => a.Merge(b));
    }

    private static Node2D? PlayArrival(Creature owner, Valkyr who, RequestKind kind)
    {
        var room = NCombatRoom.Instance!;
        if (!ResourceLoader.Exists(ImagePath(who))) return null;
        var texture = GD.Load<Texture2D>(ImagePath(who));

        var behindPlayer = kind is RequestKind.Block or RequestKind.Support;
        var container = behindPlayer ? room.BackCombatVfxContainer : room.CombatVfxContainer;
        var holder = new Node2D { Name = "Valkyr" + who };
        var sprite = new Sprite2D
        {
            Name = "Sprite",
            Texture = texture,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Scale = Vector2.One * PixelScale,
        };
        holder.AddChild(sprite);
        container.AddChild(holder);

        switch (kind)
        {
            case RequestKind.Attack:
            {
                if (EnemiesBounds(owner) is not { } enemies) break;
                var height = enemies.Position.Y - texture.GetHeight() * PixelScale * 0.6f;
                holder.GlobalPosition = new Vector2(enemies.Position.X - 60f, height);
                Teleport(holder, who, appearing: true);
                // Flies above the enemies
                var tween = holder.CreateTween();
                tween.TweenInterval(0.1);
                tween.TweenProperty(holder, "global_position", new Vector2(enemies.GetCenter().X, height - 20f), 0.35)
                    .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                break;
            }
            case RequestKind.Debuff:
            {
                if (EnemiesBounds(owner) is not { } enemies) break;
                holder.GlobalPosition = new Vector2(enemies.Position.X - texture.GetWidth() * PixelScale * 0.8f,
                    enemies.End.Y - texture.GetHeight() * PixelScale * 0.5f);
                Teleport(holder, who, appearing: true);
                foreach (var enemy in owner.CombatState!.Enemies.Where(e => e.IsAlive))
                {
                    BlackLight(enemy);
                }
                break;
            }
            default:
            {
                if (GlobalBounds(owner) is not { } player) break;
                holder.GlobalPosition = new Vector2(player.Position.X + player.Size.X * 0.1f,
                    player.GetCenter().Y - player.Size.Y * 0.2f);
                Teleport(holder, who, appearing: true);
                Shine(owner, ColorOf(who));
                break;
            }
        }
        return holder;
    }

    /// <summary>Instant transmission: a coloured beam, the sprite snapping in (or out) from a thin vertical line.</summary>
    private static void Teleport(Node2D holder, Valkyr who, bool appearing)
    {
        if (holder.GetNodeOrNull<Sprite2D>("Sprite") is not { } sprite) return;
        var color = ColorOf(who);
        var full = Vector2.One * PixelScale;
        var line = new Vector2(PixelScale * 0.06f, PixelScale * 2.4f);
        var bright = new Color(4f, 4f, 4f);

        var beamHeight = (sprite.Texture?.GetHeight() ?? 60) * PixelScale * 3f;
        var beam = new ColorRect
        {
            Color = new Color(color.R, color.G, color.B, 0.9f),
            Size = new Vector2(10f, beamHeight),
            Position = new Vector2(-5f, -beamHeight * 0.5f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        holder.AddChild(beam);
        var beamTween = beam.CreateTween().SetParallel();
        beamTween.TweenProperty(beam, "size:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "position:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "modulate:a", 0f, 0.22);
        beamTween.Chain().TweenCallback(Callable.From(beam.QueueFree));

        var tween = sprite.CreateTween().SetParallel();
        if (appearing)
        {
            sprite.Scale = line;
            sprite.Modulate = bright;
            tween.TweenProperty(sprite, "scale", full, 0.14).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "modulate", Colors.White, 0.25);
            // Hovering
            tween.Chain().TweenCallback(Callable.From(() => Hover(sprite)));
        }
        else
        {
            tween.TweenProperty(sprite, "scale", line, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(sprite, "modulate", new Color(4f, 4f, 4f, 0f), 0.12);
            tween.Chain().TweenInterval(0.15);
            tween.Chain().TweenCallback(Callable.From(holder.QueueFree));
        }
    }

    private static void Hover(Sprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite)) return;
        var tween = sprite.CreateTween().SetLoops();
        tween.TweenProperty(sprite, "position:y", -6f, 0.6).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(sprite, "position:y", 0f, 0.6).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>The player shines in the Valkyr's colour for a moment.</summary>
    private static void Shine(Creature creature, Color color)
    {
        var visuals = creature.GetCreatureNode()?.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals)) return;
        var original = visuals.Modulate;
        var tween = visuals.CreateTween();
        tween.TweenInterval(0.12);
        tween.TweenProperty(visuals, "modulate", new Color(color.R * 1.6f, color.G * 1.6f, color.B * 1.6f, original.A), 0.15);
        tween.TweenProperty(visuals, "modulate", original, 0.4);
    }

    /// <summary>Noire's black light: the enemy darkens and shakes a little.</summary>
    private static void BlackLight(Creature enemy)
    {
        var visuals = enemy.GetCreatureNode()?.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals)) return;
        var original = visuals.Modulate;
        var tween = visuals.CreateTween();
        tween.TweenInterval(0.12);
        tween.TweenProperty(visuals, "modulate", new Color(0.3f, 0.15f, 0.4f, original.A), 0.15);
        tween.TweenInterval(0.35);
        tween.TweenProperty(visuals, "modulate", original, 0.3);

        var start = visuals.Position;
        var shake = visuals.CreateTween();
        shake.TweenInterval(0.15);
        for (var i = 0; i < 6; i++)
        {
            shake.TweenProperty(visuals, "position", start + new Vector2(i % 2 == 0 ? 6f : -6f, 0f), 0.04);
        }
        shake.TweenProperty(visuals, "position", start, 0.04);
    }

    // ── Dialogue ─────────────────────────────────────────────────────────────

    /// <summary>
    /// combat_messages keys: VALKYR.{CHARACTER}.{POOL}.{n}.{line}.{V|P}, V = the Valkyr speaks, P = the player.
    /// Pools: ANY, {VALKYR}, {VALKYR}_SOLO, {VALKYR}_MULTI, and their _BERSERK versions for Shion (only those while Berserk).
    /// </summary>
    private static string? CharacterKey(Creature owner) => owner.Player?.Character switch
    {
        Character.ShionTheBruiser => "SHION",
        Character.SeelsTheReckless => "SEELS",
        _ => null,
    };

    /// <summary>Plays one exchange; returns how long it lasts (seconds), 0 when there's nothing to say.</summary>
    private static double PlayDialogue(Creature owner, Valkyr who, Node2D valkyrNode, int roll)
    {
        if (CharacterKey(owner) is not { } character || owner.IsDead) return 0;
        var valkyr = who.ToString().ToUpperInvariant();
        var multi = (owner.CombatState?.Players.Count ?? 1) > 1;
        var berserk = character == "SHION" && ShionMechanicsHelper.IsBerserk(owner);

        string[] pools = berserk
            ? ["ANY_BERSERK", valkyr + "_BERSERK"]
            : ["ANY", valkyr, valkyr + (multi ? "_MULTI" : "_SOLO")];
        var dialogues = pools.SelectMany(pool => Enumerable.Range(0, DialogueCount($"VALKYR.{character}.{pool}"))
            .Select(n => $"VALKYR.{character}.{pool}.{n}")).ToList();
        if (dialogues.Count == 0) return 0;

        var dialogue = dialogues[roll % dialogues.Count];
        var delay = 0.35;
        for (var line = 0; ; line++)
        {
            var valkyrKey = $"{dialogue}.{line}.V";
            var playerKey = $"{dialogue}.{line}.P";
            var byValkyr = LocString.Exists(Table, valkyrKey);
            if (!byValkyr && !LocString.Exists(Table, playerKey)) break;

            var text = new LocString(Table, byValkyr ? valkyrKey : playerKey).GetFormattedText();
            var seconds = Math.Max(1.6, text.Length * 0.07);
            var at = delay;
            valkyrNode.GetTree().CreateTimer(at).Timeout += () =>
            {
                if (byValkyr) SayAsValkyr(owner, who, valkyrNode, text, seconds);
                else SayAsPlayer(owner, text, seconds);
            };
            delay += seconds + 0.15;
        }
        return delay;
    }

    private static int DialogueCount(string prefix)
    {
        var n = 0;
        while (LocString.Exists(Table, $"{prefix}.{n}.0.V") || LocString.Exists(Table, $"{prefix}.{n}.0.P")) n++;
        return n;
    }

    private static void SayAsValkyr(Creature owner, Valkyr who, Node2D valkyrNode, string text, double seconds)
    {
        if (!GodotObject.IsInstanceValid(valkyrNode)) return;
        var height = (valkyrNode.GetNodeOrNull<Sprite2D>("Sprite")?.Texture?.GetHeight() ?? 60) * PixelScale * 0.5f;
        var side = valkyrNode.GlobalPosition.X > owner.GetCreatureNode()?.GlobalPosition.X + 400f ? DialogueSide.Right : DialogueSide.Left;
        var bubble = NSpeechBubbleVfx.Create(text, side, valkyrNode.GlobalPosition - new Vector2(0f, height), seconds, BubbleColorOf(who));
        if (bubble != null) owner.GetVfxContainer()?.AddChildSafely(bubble);
    }

    private static void SayAsPlayer(Creature owner, string text, double seconds)
    {
        if (owner.IsDead) return;
        var color = owner.Player?.Character is Character.ShionTheBruiser ? VfxColor.Purple : VfxColor.Red;
        var bubble = NSpeechBubbleVfx.Create(text, owner, seconds, color);
        if (bubble != null) owner.GetVfxContainer()?.AddChildSafely(bubble);
    }
}
