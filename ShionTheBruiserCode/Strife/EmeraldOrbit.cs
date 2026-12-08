using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Chaos Emeralds the Act 4 Architect still holds. Visual only. Since 2026-12-01:
/// <list type="bullet">
/// <item>They circle around him (a flat ellipse, the far half behind his body), except the one on his staff
/// (<see cref="StrifeArchitect.StaffEmeralds"/>), which sit at <see cref="StaffAnchor"/> (side by side when there are two).</item>
/// <item>Given to a boss (<see cref="StrifeArchitect.EmeraldGiven"/>): the emerald leaves the orbit and flies to the middle
/// of the room, where it shines brightly until it's won back.</item>
/// <item>Won back (<see cref="StrifeArchitect.EmeraldReturned"/>): it pops out of the middle of the room (or his staff),
/// flies to each player and circles above their head from then on.</item>
/// </list>
/// Since 2026-11-29, before he takes them: during his opening lines (<see cref="StrifeArchitectIntro"/>) and at the start
/// of the fight (<see cref="StrifeArchitect.FightStarted"/>), each player's emeralds circle around them. At the start of
/// the first turn (<see cref="StrifeArchitect.EmeraldsTaken"/>) they all fly up into his orbit.
/// The orbit is kept between changes (<see cref="StrifeArchitect.EmeraldsChanged"/>): the remaining emeralds ease into
/// their new slots instead of jumping.
/// </summary>
public static class EmeraldOrbit
{
    private const string NodeName = "StrifeEmeraldOrbit";
    private const float EmeraldSize = 46f;
    private const float TurnsPerSecond = 0.12f;
    private const float BobAmplitude = 6f;
    private const float FadeTime = 0.3f;

    /// <summary>Smallest half-width of his ring (its half-height is <see cref="RingFlatness"/> of it).</summary>
    private const float MinRingRadius = 220f;
    private const float RingFlatness = 0.3f;

    /// <summary>Where his staff's emerald sits, as a fraction of his body's rectangle (from its top left).</summary>
    private static readonly Vector2 StaffAnchor = new(0.2f, 0.12f); //todo : place on the staff

    /// <summary>Where a boss's emeralds shine, as a fraction of the visible area, and the gap between them.</summary>
    private static readonly Vector2 CenterAnchor = new(0.5f, 0.3f);
    private const float CenterGap = 70f;
    private const float CenterScale = 1.4f;

    private const float FlightTime = 0.75f;
    private const float AbsorbTime = 0.3f;
    private const float PopTime = 0.35f;
    private const float HoverTime = 0.3f;
    private const float PlayerStagger = 0.12f;

    private static bool _subscribed;
    private static Orbit? _orbit;

    /// <summary>The emerald on his staff, and the ones shining in the middle of the room (by color).</summary>
    /// <summary>The emeralds shown on his staff, by color.</summary>
    private static readonly Dictionary<ChaosEmeraldColor, Sprite2D> StaffSprites = new();
    private static Node2D? _center;
    private static readonly Dictionary<ChaosEmeraldColor, Sprite2D> CenterSprites = [];
    /// <summary>Emeralds flying to the middle of the room (they show up there once they arrive).</summary>
    private static readonly HashSet<ChaosEmeraldColor> Incoming = [];

    /// <summary>Emeralds circling around each player (before he takes them) and above them (won back).</summary>
    private static readonly Dictionary<Creature, Orbit> Around = [];
    private static readonly Dictionary<Creature, Orbit> Above = [];

    private const float AboveGap = 50f;
    private static readonly Vector2 AboveRadius = new(90f, 22f);

    /// <summary>Where each boss carrying an emerald was last seen (global), in case its node is gone when it's beaten.</summary>
    private static readonly Dictionary<Creature, Vector2> LastBearerCenter = [];

    /// <summary>Called once at mod load.</summary>
    public static void Init()
    {
        if (_subscribed) return;
        _subscribed = true;
        StrifeArchitect.EmeraldsChanged += architect => Callable.From(() => Sync(architect)).CallDeferred();
        StrifeArchitect.FightStarted += architect => Callable.From(() => ShowAroundPlayers(architect.CombatState.Players)).CallDeferred();
        StrifeArchitect.EmeraldsTaken += architect => Callable.From(() => Take(architect)).CallDeferred();
        StrifeArchitect.EmeraldGiven += (architect, color, bearer) =>
            Callable.From(() => Give(architect, color, bearer)).CallDeferred();
        StrifeArchitect.EmeraldReturned += (architect, color, bearer) => Callable.From(() =>
        {
            // The Emerald wheel button flashes once the emerald reaches the local player (right away if it can't fly)
            if (!Return(architect, color, bearer)) EmeraldWheelButtonFlash.Request();
        }).CallDeferred();
    }

    // ── Orbit ────────────────────────────────────────────────────────────────

    private sealed class Entry
    {
        public required ChaosEmeraldColor Color;
        public required Sprite2D Sprite;
        public required Vector2 BaseScale;
        public float Phase;
        public float TargetPhase;
        public float Alpha;
        public bool Leaving;
    }

    private sealed class Orbit
    {
        public required Node2D Node;
        public required Vector2 Center;
        public required Vector2 Radius;
        /// <summary>Around a player: the layer behind their body, for the far half of the ring (<see cref="BodyOrbit"/>).</summary>
        public Node2D? Back;
        public readonly List<Entry> Entries = [];
        public double Time;
    }

    private static Orbit? GetOrbit(StrifeArchitect architect, bool create)
    {
        if (_orbit != null && GodotObject.IsInstanceValid(_orbit.Node) && _orbit.Node.IsInsideTree()) return _orbit;
        _orbit = null;
        if (!create) return null;

        // Around his body: the far half of the ring passes behind him
        var node = architect.Creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals) || !visuals.IsInsideTree()) return null;
        var body = BodyOrbit.BodyRect(visuals);
        var orbitNode = BodyOrbit.CreateLayers(visuals, NodeName, body.GetCenter(), out var back);
        orbitNode.ZIndex = 0;
        var width = Math.Max(Math.Max(visuals.Bounds.Size.X, body.Size.X) * 0.75f, MinRingRadius);
        var orbit = new Orbit
        {
            Node = orbitNode,
            Back = back,
            Center = Vector2.Zero,
            Radius = new Vector2(width, width * RingFlatness),
        };
        _orbit = orbit;
        LastBearerCenter.Clear();

        var tree = orbitNode.GetTree();
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(orbitNode))
            {
                tree.ProcessFrame -= Tick;
                return;
            }
            Step(orbit, orbitNode.GetProcessDeltaTime());
        }
        tree.ProcessFrame += Tick;
        orbitNode.TreeExiting += () => tree.ProcessFrame -= Tick;
        return orbit;
    }

    /// <summary>Adds the emeralds he holds that aren't circling yet, fades out the ones he no longer holds.</summary>
    private static void Sync(StrifeArchitect architect)
    {
        if (TestMode.IsOn) return;
        List<ChaosEmeraldColor> colors = architect.Creature.IsDead ? [] : architect.OrbitingEmeralds.ToList();
        if (GetOrbit(architect, colors.Count > 0) is { } orbit) SyncEntries(orbit, colors);
        SyncStaff(architect);
        SyncCenter(architect);
    }

    // ── His staff ────────────────────────────────────────────────────────────

    private static bool IsValid(Node? node) => node != null && GodotObject.IsInstanceValid(node) && node.IsInsideTree();

    /// <summary>Spacing between two staff emeralds, as a fraction of his body width.</summary>
    private const float StaffSpacing = 0.07f;

    private static void SyncStaff(StrifeArchitect architect)
    {
        List<ChaosEmeraldColor> colors = architect.Creature.IsDead ? [] : architect.StaffEmeralds.ToList();
        foreach (var (color, sprite) in StaffSprites.ToList())
        {
            if (colors.Contains(color) && IsValid(sprite)) continue;
            if (IsValid(sprite)) sprite.QueueFree();
            StaffSprites.Remove(color);
        }
        if (colors.Count == 0) return;

        var node = architect.Creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !IsValid(visuals)) return;
        var body = BodyOrbit.BodyRect(visuals);
        for (var i = 0; i < colors.Count; i++)
        {
            var color = colors[i];
            var shift = (i - (colors.Count - 1) / 2f) * StaffSpacing * body.Size.X;
            var at = body.Position + body.Size * StaffAnchor + new Vector2(shift, 0f);
            if (StaffSprites.TryGetValue(color, out var existing))
            {
                existing.Position = at;
                continue;
            }
            var sprite = CreateEmerald(color, out var baseScale);
            if (sprite == null) continue;
            sprite.Name = $"StrifeStaffEmerald{color}";
            sprite.SetMeta("emerald_color", (int)color);
            sprite.Position = at;
            visuals.AddChild(sprite);
            StaffSprites[color] = sprite;
            Pulse(sprite, baseScale, 0.25f);
        }
    }

    // ── The middle of the room ───────────────────────────────────────────────

    private static Node2D? GetCenter(bool create)
    {
        if (IsValid(_center)) return _center;
        _center = null;
        CenterSprites.Clear();
        if (!create || NCombatRoom.Instance?.CombatVfxContainer is not { } container || !IsValid(container)) return null;
        var node = new Node2D { Name = "StrifeEmeraldCenter" };
        container.AddChild(node);
        var visible = node.GetViewport().GetVisibleRect();
        node.GlobalPosition = visible.Position + visible.Size * CenterAnchor;
        _center = node;
        return node;
    }

    /// <summary>Where that emerald shines among the boss's ones (global).</summary>
    private static Vector2? CenterSlot(StrifeArchitect architect, ChaosEmeraldColor color)
    {
        if (GetCenter(true) is not { } center) return null;
        var colors = architect.CenterEmeralds.ToList();
        var index = Math.Max(0, colors.IndexOf(color));
        var count = Math.Max(1, colors.Count);
        return center.GlobalPosition + new Vector2((index - (count - 1) * 0.5f) * CenterGap, 0f);
    }

    private static void SyncCenter(StrifeArchitect architect)
    {
        var colors = architect.Creature.IsDead ? [] : architect.CenterEmeralds.Where(c => !Incoming.Contains(c)).ToList();
        var center = GetCenter(colors.Count > 0);
        if (center == null) return;
        foreach (var (color, sprite) in CenterSprites.ToList())
        {
            if (colors.Contains(color)) continue;
            CenterSprites.Remove(color);
            if (GodotObject.IsInstanceValid(sprite)) sprite.QueueFree();
        }
        foreach (var color in colors)
        {
            if (!CenterSprites.ContainsKey(color))
            {
                var sprite = CreateEmerald(color, out var baseScale);
                if (sprite == null) continue;
                sprite.SetMeta("emerald_color", (int)color);
                center.AddChild(sprite);
                CenterSprites[color] = sprite;
                Pulse(sprite, baseScale * CenterScale, 1f);
            }
            if (CenterSlot(architect, color) is { } slot) CenterSprites[color].GlobalPosition = slot;
        }
    }

    /// <summary>An additive glow that keeps pulsing (<paramref name="strength"/> 1 = very bright).</summary>
    private static void Pulse(Sprite2D sprite, Vector2 baseScale, float strength)
    {
        sprite.Scale = baseScale;
        var glow = new Sprite2D
        {
            Texture = sprite.Texture,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            ShowBehindParent = false,
        };
        sprite.AddChild(glow);
        var tree = sprite.GetTree();
        var time = 0d;
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(sprite) || !GodotObject.IsInstanceValid(glow))
            {
                tree.ProcessFrame -= Tick;
                return;
            }
            time += sprite.GetProcessDeltaTime();
            var wave = (MathF.Sin((float)time * 3f) + 1f) * 0.5f;
            glow.Scale = Vector2.One * (1.15f + 0.45f * wave * strength);
            glow.Modulate = new Color(1f, 1f, 1f, (0.25f + 0.5f * wave) * strength);
        }
        tree.ProcessFrame += Tick;
        sprite.TreeExiting += () => tree.ProcessFrame -= Tick;
    }

    private static void SyncEntries(Orbit orbit, IReadOnlyCollection<ChaosEmeraldColor> colors)
    {
        foreach (var entry in orbit.Entries.Where(e => !e.Leaving && !colors.Contains(e.Color)))
        {
            entry.Leaving = true;
        }
        foreach (var color in colors.Where(c => orbit.Entries.All(e => e.Leaving || e.Color != c)))
        {
            var sprite = CreateEmerald(color, out var baseScale);
            if (sprite == null) continue;
            orbit.Node.AddChild(sprite);
            orbit.Entries.Add(new Entry { Color = color, Sprite = sprite, BaseScale = baseScale });
        }
        Respace(orbit);
        Step(orbit, 0);
    }

    /// <summary>Spreads the circling emeralds evenly; new ones start in their slot, the others ease towards theirs.</summary>
    private static void Respace(Orbit orbit)
    {
        var alive = orbit.Entries.Where(e => !e.Leaving).ToList();
        for (var i = 0; i < alive.Count; i++)
        {
            alive[i].TargetPhase = (float)Math.Tau * i / alive.Count;
            if (alive[i].Alpha <= 0f) alive[i].Phase = alive[i].TargetPhase;
        }
    }

    private static void Step(Orbit orbit, double delta)
    {
        orbit.Time += delta;
        var dt = (float)delta;
        foreach (var entry in orbit.Entries.ToList())
        {
            if (entry.Leaving)
            {
                entry.Alpha = Math.Max(entry.Alpha - dt / FadeTime, 0f);
                if (entry.Alpha <= 0f)
                {
                    entry.Sprite.QueueFree();
                    orbit.Entries.Remove(entry);
                    continue;
                }
            }
            else
            {
                entry.Alpha = Math.Min(entry.Alpha + dt / FadeTime, 1f);
                entry.Phase = Mathf.LerpAngle(entry.Phase, entry.TargetPhase, Math.Min(dt * 3f, 1f));
            }

            var angle = entry.Phase + (float)(orbit.Time * TurnsPerSecond * Math.Tau);
            var depth = (MathF.Sin(angle) + 1f) * 0.5f; // 0 = behind him, 1 = in front
            var sprite = entry.Sprite;
            sprite.Position = orbit.Center + new Vector2(
                MathF.Cos(angle) * orbit.Radius.X,
                MathF.Sin(angle) * orbit.Radius.Y + MathF.Sin((float)orbit.Time * 2.2f + entry.Phase * 3f) * BobAmplitude);
            sprite.Scale = entry.BaseScale * (0.75f + 0.35f * depth);
            var shade = 0.6f + 0.4f * depth;
            sprite.Modulate = new Color(shade, shade, shade, entry.Alpha);
            if (orbit.Back != null)
            {
                // Around a player: the far half passes behind their body
                BodyOrbit.SetSide(sprite, orbit.Node, orbit.Back, depth > 0.5f);
            }
            else
            {
                // Near side of the ring over the far side (never below 0: that would drop behind the background)
                sprite.ZIndex = depth > 0.5f ? 1 : 0;
            }
        }
    }

    // ── Around / above the players ──────────────────────────────────────────

    /// <summary>
    /// An orbit attached to a player's visuals (it follows them): around their body, or flat above their head. Recreated
    /// if their node changed (the intro's room and the fight's).
    /// </summary>
    private static Orbit? GetPlayerOrbit(Creature creature, bool above, bool create)
    {
        var orbits = above ? Above : Around;
        if (orbits.TryGetValue(creature, out var existing) && GodotObject.IsInstanceValid(existing.Node) && existing.Node.IsInsideTree())
            return existing;
        orbits.Remove(creature);
        if (!create) return null;

        var node = creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals) || !visuals.IsInsideTree()) return null;
        // Centered on the body as it's drawn (modded characters' sprites are often offset from their Bounds)
        var body = BodyOrbit.BodyRect(visuals);
        Node2D orbitNode;
        Node2D? back = null;
        if (above)
        {
            orbitNode = new Node2D { Name = "EmeraldsAbove", Position = body.Position + new Vector2(body.Size.X * 0.5f, -AboveGap) };
            visuals.AddChild(orbitNode);
        }
        else
        {
            orbitNode = BodyOrbit.CreateLayers(visuals, "EmeraldsAround", body.GetCenter(), out back);
        }
        var width = Math.Max(Math.Max(visuals.Bounds.Size.X, body.Size.X) * 0.75f, 150f);
        var orbit = new Orbit
        {
            Node = orbitNode,
            Back = back,
            Center = Vector2.Zero,
            Radius = above ? AboveRadius : new Vector2(width, width * 0.4f),
        };
        orbits[creature] = orbit;

        var tree = orbitNode.GetTree();
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(orbitNode))
            {
                tree.ProcessFrame -= Tick;
                return;
            }
            Step(orbit, orbitNode.GetProcessDeltaTime());
        }
        tree.ProcessFrame += Tick;
        orbitNode.TreeExiting += () => tree.ProcessFrame -= Tick;
        return orbit;
    }

    /// <summary>Each player's emeralds circle around them (his opening lines, fight start), until he takes them.</summary>
    public static void ShowAroundPlayers(IEnumerable<MegaCrit.Sts2.Core.Entities.Players.Player> players)
    {
        if (TestMode.IsOn) return;
        foreach (var player in players)
        {
            if (player.Creature.IsDead) continue;
            var colors = ChaosEmeraldHelper.HeldColors(player);
            if (GetPlayerOrbit(player.Creature, false, colors.Count > 0) is { } orbit) SyncEntries(orbit, colors);
        }
    }

    /// <summary>He takes them: every emerald circling a player flies up into his orbit.</summary>
    private static void Take(StrifeArchitect architect)
    {
        if (TestMode.IsOn) return;
        var sky = GetOrbit(architect, true);
        Vector2? SkyCenter() => sky != null && GodotObject.IsInstanceValid(sky.Node) ? sky.Node.GlobalPosition : Center(architect.Creature);

        var any = false;
        foreach (var (creature, orbit) in Around.ToList())
        {
            Around.Remove(creature);
            if (!GodotObject.IsInstanceValid(orbit.Node)) continue;
            var i = 0;
            foreach (var entry in orbit.Entries.Where(e => !e.Leaving && GodotObject.IsInstanceValid(e.Sprite)))
            {
                var flyer = SpawnFlyer(entry.Color, entry.Sprite.GlobalPosition, entry.Sprite.GlobalScale);
                if (flyer == null) continue;
                any = true;
                var delay = i++ * 0.06f;
                flyer.GetTree().CreateTimer(delay).Timeout += () =>
                {
                    if (GodotObject.IsInstanceValid(flyer)) Fly(flyer, SkyCenter, FlightTime, () => Absorb(flyer));
                };
            }
            orbit.Node.QueueFree();
        }
        // His orbit fills up as they arrive
        if (!any || sky == null) Sync(architect);
        else sky.Node.GetTree().CreateTimer(FlightTime).Timeout += () => Sync(architect);
    }

    /// <summary>A won-back emerald joins the ones circling above that player.</summary>
    private static void AddAbove(Creature creature, ChaosEmeraldColor color)
    {
        if (GetPlayerOrbit(creature, true, true) is not { } orbit) return;
        var colors = orbit.Entries.Where(e => !e.Leaving).Select(e => e.Color).Append(color).Distinct().ToList();
        SyncEntries(orbit, colors);
    }

    /// <summary>Where a won-back emerald flies: the center of the player's "above" orbit (or above their head).</summary>
    private static Vector2? AboveCenter(Creature creature)
    {
        if (GetPlayerOrbit(creature, true, true) is { } orbit && GodotObject.IsInstanceValid(orbit.Node)) return orbit.Node.GlobalPosition;
        return Center(creature);
    }

    // ── Given to a boss ──────────────────────────────────────────────────────

    /// <summary>The emerald leaves his orbit and flies to the middle of the room, where it shines until it's won back.</summary>
    private static void Give(StrifeArchitect architect, ChaosEmeraldColor color, Creature bearer)
    {
        if (TestMode.IsOn) return;
        RememberBearer(bearer);

        Vector2 from;
        Vector2 scale;
        var orbit = GetOrbit(architect, false);
        var entry = orbit?.Entries.FirstOrDefault(e => e.Color == color && !e.Leaving);
        if (orbit != null && entry != null)
        {
            from = entry.Sprite.GlobalPosition;
            scale = entry.Sprite.GlobalScale;
            entry.Sprite.QueueFree();
            orbit.Entries.Remove(entry);
            Respace(orbit);
        }
        else if (Center(architect.Creature) is { } architectCenter)
        {
            from = architectCenter;
            scale = Vector2.Zero; // Read from the texture below
        }
        else return;

        var flyer = SpawnFlyer(color, from, scale);
        if (flyer == null) return;
        Incoming.Add(color);
        Fly(flyer, () => CenterSlot(architect, color), FlightTime, () =>
        {
            Incoming.Remove(color);
            Burst(color, flyer.GlobalPosition, flyer.Scale);
            flyer.QueueFree();
            SyncCenter(architect);
        });
    }

    private static void RememberBearer(Creature bearer)
    {
        if (Center(bearer) is { } center) LastBearerCenter[bearer] = center;
    }

    private static Vector2? BearerCenter(Creature bearer)
    {
        if (Center(bearer) is { } center)
        {
            LastBearerCenter[bearer] = center;
            return center;
        }
        return LastBearerCenter.TryGetValue(bearer, out var last) ? last : null;
    }

    // ── Won back ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The emerald pops back out of the beaten boss, then flies to each player and circles above them. Returns whether one flies to the local
    /// player (it flashes the Emerald wheel button when it's absorbed).
    /// </summary>
    private static bool Return(StrifeArchitect architect, ChaosEmeraldColor color, Creature? bearer)
    {
        if (TestMode.IsOn) return false;
        Vector2? from = null;
        // From his staff, or from the middle of the room (the boss's emeralds), else from the boss itself
        if (bearer == architect.Creature && StaffSprites.Remove(color, out var staff) && IsValid(staff))
        {
            from = staff.GlobalPosition;
            staff.QueueFree();
        }
        else if (CenterSprites.Remove(color, out var centered) && GodotObject.IsInstanceValid(centered))
        {
            from = centered.GlobalPosition;
            centered.QueueFree();
        }
        Incoming.Remove(color);
        from ??= (bearer != null ? BearerCenter(bearer) : null) ?? Center(architect.Creature);
        if (bearer != null) LastBearerCenter.Remove(bearer);
        if (from is not { } start) return false;

        var players = architect.Creature.CombatState?.Players
            .Where(p => p.Creature.IsAlive && p.Creature.GetCreatureNode() != null)
            .ToList() ?? [];
        var flashes = false;

        for (var i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var flyer = SpawnFlyer(color, start, Vector2.Zero);
            if (flyer == null) return flashes;
            var isMe = LocalContext.IsMe(player);
            flashes |= isMe;
            var fullScale = flyer.Scale;
            flyer.Scale = Vector2.Zero;
            var delay = i * PlayerStagger;

            // Pops out of the boss with a flash, hovers a moment, then flies to its player
            Animate(flyer, delay + PopTime + HoverTime, t =>
            {
                var time = t * (delay + PopTime + HoverTime);
                var pop = Math.Clamp((time - delay) / PopTime, 0f, 1f);
                flyer.Scale = fullScale * BackOut(pop);
                var glow = 1f + 1.5f * (1f - pop);
                flyer.Modulate = new Color(glow, glow, glow);
                flyer.GlobalPosition = start + new Vector2(0f, -MathF.Sin(Math.Clamp((time - delay) / (PopTime + HoverTime), 0f, 1f) * MathF.PI) * 18f);
            }, () =>
            {
                Fly(flyer, () => AboveCenter(player.Creature), FlightTime, () =>
                {
                    // Circles above them from now on
                    flyer.QueueFree();
                    AddAbove(player.Creature, color);
                    if (isMe) EmeraldWheelButtonFlash.Request();
                });
            });
            if (delay <= 0f) Burst(color, start, fullScale);
            else flyer.GetTree().CreateTimer(delay).Timeout += () => Burst(color, start, fullScale);
        }
        return flashes;
    }

    // ── Flights ──────────────────────────────────────────────────────────────

    private static Sprite2D? CreateEmerald(ChaosEmeraldColor color, out Vector2 baseScale)
    {
        baseScale = Vector2.One;
        var path = $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(color)}.png".RelicImagePath();
        if (!ResourceLoader.Exists(path)) return null;
        var texture = GD.Load<Texture2D>(path);
        var size = Math.Max(texture.GetWidth(), texture.GetHeight());
        baseScale = Vector2.One * (EmeraldSize / Math.Max(1, size));
        return new Sprite2D { Texture = texture, Scale = baseScale };
    }

    /// <summary>An emerald in the combat VFX layer (over every creature), at a global position.</summary>
    private static Sprite2D? SpawnFlyer(ChaosEmeraldColor color, Vector2 at, Vector2 scale)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container || !GodotObject.IsInstanceValid(container)) return null;
        var sprite = CreateEmerald(color, out var baseScale);
        if (sprite == null) return null;
        sprite.SetMeta("emerald_color", (int)color);
        container.AddChild(sprite);
        sprite.GlobalPosition = at;
        sprite.Scale = scale == Vector2.Zero ? baseScale : scale;
        return sprite;
    }

    /// <summary>Arcs the sprite to a target that can move (it's re-read every frame), then calls <paramref name="arrived"/>.</summary>
    private static void Fly(Sprite2D sprite, Func<Vector2?> target, float duration, Action arrived)
    {
        var from = sprite.GlobalPosition;
        var startScale = sprite.Scale;
        // Slightly bigger than in the orbit while it travels
        var endScale = sprite.Texture is { } texture
            ? Vector2.One * (EmeraldSize * 1.2f / Math.Max(1, Math.Max(texture.GetWidth(), texture.GetHeight())))
            : startScale;
        var lastTarget = target() ?? from;
        Animate(sprite, duration, t =>
        {
            lastTarget = target() ?? lastTarget;
            var k = (1f - MathF.Cos(t * MathF.PI)) * 0.5f; // Sine in-out
            // Quadratic arc: up and over, higher for longer trips
            var mid = (from + lastTarget) * 0.5f + new Vector2(0f, -Math.Max(80f, from.DistanceTo(lastTarget) * 0.35f));
            var a = from.Lerp(mid, k);
            var b = mid.Lerp(lastTarget, k);
            sprite.GlobalPosition = a.Lerp(b, k);
            sprite.Scale = startScale.Lerp(endScale, k);
            sprite.Rotation = MathF.Sin(t * MathF.PI) * 0.4f;
            sprite.Modulate = Colors.White;
        }, arrived);
    }

    /// <summary>Shrinks into its target's center with a bright flash.</summary>
    private static void Absorb(Sprite2D sprite)
    {
        var scale = sprite.Scale;
        var at = sprite.GlobalPosition;
        var rotation = sprite.Rotation;
        if (sprite.HasMeta("emerald_color"))
        {
            Burst((ChaosEmeraldColor)sprite.GetMeta("emerald_color").AsInt32(), at, scale);
        }
        Animate(sprite, AbsorbTime, t =>
        {
            var k = t * t;
            sprite.Scale = scale * (1f + 0.25f * MathF.Sin(t * MathF.PI) - k);
            var glow = 1f + 2f * t;
            sprite.Modulate = new Color(glow, glow, glow, 1f - k);
            sprite.Rotation = rotation + t * 3f;
        }, sprite.QueueFree);
    }

    /// <summary>A glowing copy of the emerald that swells and fades (additive).</summary>
    private static void Burst(ChaosEmeraldColor color, Vector2 at, Vector2 scale)
    {
        var glow = SpawnFlyer(color, at, scale);
        if (glow == null) return;
        glow.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        Animate(glow, 0.45f, t =>
        {
            glow.Scale = scale * (1f + 2.2f * t);
            glow.Modulate = new Color(1f, 1f, 1f, 0.9f * (1f - t));
        }, glow.QueueFree);
    }

    /// <summary>Runs <paramref name="step"/> every frame with t from 0 to 1 over <paramref name="duration"/>.</summary>
    private static void Animate(Node node, float duration, Action<float> step, Action? done)
    {
        var tree = node.GetTree();
        if (tree == null) return;
        var time = 0d;
        void Tick()
        {
            if (!GodotObject.IsInstanceValid(node))
            {
                tree.ProcessFrame -= Tick;
                return;
            }
            time += node.GetProcessDeltaTime();
            var t = duration <= 0f ? 1f : Math.Clamp((float)(time / duration), 0f, 1f);
            step(t);
            if (t < 1f) return;
            tree.ProcessFrame -= Tick;
            done?.Invoke();
        }
        tree.ProcessFrame += Tick;
        step(0f);
    }

    /// <summary>Overshoots a little, then settles at 1.</summary>
    private static float BackOut(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        var u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    /// <summary>A creature's center on screen (its hitbox), or null when it has no node.</summary>
    private static Vector2? Center(Creature creature)
    {
        var node = creature.GetCreatureNode();
        if (node?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals) || !visuals.IsInsideTree()) return null;
        return visuals.Bounds.GetGlobalRect().GetCenter();
    }
}
