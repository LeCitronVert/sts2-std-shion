using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Singletons;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;
using static ShionTheBruiser.ShionTheBruiserCode.Strife.FinaleFx;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Every character's super attack in the Architect finale (<see cref="StrifeFinale"/>), following the spec's
/// choreographies. Each one hands out its <see cref="FinaleHits"/> (what's left is shown by the director). Visual only.
/// </summary>
internal static class StrifeFinaleAttacks
{
    /// <summary>The ancients' volley: this many explosions.</summary>
    public const int AncientVolleyHits = 9;

    private static readonly Color Purple = new(0.55f, 0.1f, 0.6f);
    private static readonly Color Blood = new(0.6f, 0.05f, 0.1f);
    private static readonly Color Green = new(0.35f, 1f, 0.45f);

    private enum Kind { Ironclad, Silent, Defect, Regent, Necrobinder, Shion, Seels, Slal, Fry, Fool, Gunvolt, Euden, Generic }

    private static Kind KindOf(FinaleActor actor) => actor.Character switch
    {
        MegaCrit.Sts2.Core.Models.Characters.Ironclad => Kind.Ironclad,
        MegaCrit.Sts2.Core.Models.Characters.Silent => Kind.Silent,
        MegaCrit.Sts2.Core.Models.Characters.Defect => Kind.Defect,
        MegaCrit.Sts2.Core.Models.Characters.Regent => Kind.Regent,
        MegaCrit.Sts2.Core.Models.Characters.Necrobinder => Kind.Necrobinder,
        Character.ShionTheBruiser => Kind.Shion,
        Character.SeelsTheReckless => Kind.Seels,
        Character.SlalTheEndless => Kind.Slal,
        Character.FryTheCommander => Kind.Fry,
        _ when actor.Character.Id.Entry == FinishThisCards.FoolId => Kind.Fool,
        _ when actor.Character.Id.Entry == FinishThisCards.GunvoltId => Kind.Gunvolt,
        _ when actor.Character.Id.Entry == EudenInterop.CharacterId => Kind.Euden,
        _ => Kind.Generic,
    };

    public static int HitCount(FinaleActor actor) => KindOf(actor) switch
    {
        Kind.Ironclad => 9,
        Kind.Silent => 10,
        Kind.Defect => 1 + DefectOrbs().Count + DefectShockHits,
        Kind.Regent => 6,
        Kind.Necrobinder => 4,
        Kind.Shion => 16,
        Kind.Seels => 7,
        Kind.Slal => SlalForms().Count + 1,
        Kind.Fry => 10,
        Kind.Fool => FoolVolleys.Sum(v => v.Length) + 1,
        Kind.Gunvolt => 12,
        Kind.Euden => EudenHits,
        _ => 5,
    };

    public static Task Play(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits) => KindOf(actor) switch
    {
        Kind.Ironclad => Ironclad(ctx, actor, hits),
        Kind.Silent => Silent(ctx, actor, actors, hits),
        Kind.Defect => Defect(ctx, actor, actors, hits),
        Kind.Regent => Regent(ctx, actor, hits),
        Kind.Necrobinder => Necrobinder(ctx, actor, actors, hits),
        Kind.Shion => Shion(ctx, actor, hits),
        Kind.Seels => Seels(ctx, actor, actors, hits),
        Kind.Slal => Slal(ctx, actor, hits),
        Kind.Fry => Fry(ctx, actor, hits),
        Kind.Fool => Fool(ctx, actor, hits),
        Kind.Gunvolt => Gunvolt(ctx, actor, hits),
        Kind.Euden => Euden(ctx, actor, hits),
        _ => Generic(ctx, actor, hits),
    };

    // ── Ironclad: 8 quick blows, then a jump into his heavy attack; slow motion, the lunge, purple blood ──
    private static async Task Ironclad(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.25f);
        await W(0.25f);
        for (var i = 0; i < 8; i++)
        {
            actor.Anim("Attack");
            await W(0.07f);
            Hit(ctx, hits, i % 2 == 0 ? "vfx/vfx_attack_blunt" : "vfx/vfx_attack_slash");
            await W(0.06f);
        }
        // The jump, playing his heavy attack
        var away = ctx.InFrontOfArchitect(actor, 0.9f);
        actor.MoveTo(away, 0.15f);
        await W(0.15f);
        actor.PlayNamed("attack_heavy", "heavyAttack");
        actor.JumpTo(ctx.InFrontOfArchitect(actor, 0.35f), 0.3f, 220f);
        await W(0.2f);
        // Time slows for .75s...
        await SlowMo(0.75f, 0.12f);
        // ...then the lunge
        actor.MoveTo(ctx.InFrontOfArchitect(actor, -0.15f), 0.07f, Tween.TransitionType.Expo, Tween.EaseType.In);
        await W(0.07f);
        Hit(ctx, hits, "vfx/vfx_bloody_impact", Purple, big: true);
        Splash(ctx.ArchitectCenter, Purple, 2.2f, 60);
        await W(0.5f);
        actor.ReturnHome(0.35f);
        await W(0.35f);
    }

    // ── Silent: a green windy haze; only her and the Architect, as silhouettes; she's behind him for 10 hits ──
    private static async Task Silent(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        // A green mist over everyone: the others barely seen under it, she and the Architect pitch black above it
        var haze = Mist(ctx, new Color(0.3f, 0.52f, 0.36f, 0.88f), 0.3f);
        var wind = Wind(ctx, new Color(0.7f, 1f, 0.75f, 0.55f));
        if (wind != null) wind.ZIndex = MistZ + 10;
        await W(0.3f);
        Isolate(ctx, [actor], actors, BlackSilhouette, hideOthers: false, raiseTo: MistZ + 5);
        await W(0.2f);
        actor.Anim("Cast");
        await W(0.45f);
        // Very quickly behind him
        actor.Fade(0f, 0.06f);
        await W(0.06f);
        actor.SnapTo(ctx.BehindArchitect(actor));
        actor.Face(false);
        actor.Fade(1f, 0.06f);
        await W(0.08f);
        for (var i = 0; i < 10; i++)
        {
            actor.Anim("Attack");
            var color = i % 2 == 0 ? Green : Purple;
            Flash(ctx.ArchitectCenter + new Vector2((float)(ctx.Cosmetic.NextDouble() - 0.5) * 80f, (float)(ctx.Cosmetic.NextDouble() - 0.5) * 120f), color, 160f, 0.18f);
            Hit(ctx, hits, "vfx/vfx_attack_slash", color);
            await W(0.09f);
        }
        await W(0.35f);
        EndIsolate();
        FadeOutAndFree(haze, 0.3f);
        FadeOutAndFree(wind, 0.3f);
        actor.Fade(0f, 0.1f);
        await W(0.12f);
        actor.ReturnHome(0f);
        actor.Fade(1f, 0.2f);
        await W(0.2f);
    }

    /// <summary>Wind streaks blowing across the whole screen, in front of everything.</summary>
    private static CpuParticles2D? Wind(FinaleContext ctx, Color color)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var view = ctx.Viewport;
        var streak = new GradientTexture2D
        {
            Width = 96,
            Height = 3,
            Gradient = new Gradient { Offsets = [0f, 0.6f, 1f], Colors = [new Color(1f, 1f, 1f, 0f), Colors.White, new Color(1f, 1f, 1f, 0f)] },
        };
        var wind = new CpuParticles2D
        {
            Texture = streak,
            Amount = 70,
            Lifetime = 0.7,
            Preprocess = 0.7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = view.Size * 0.5f,
            Direction = Vector2.Left,
            Spread = 4f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 1400f,
            InitialVelocityMax = 2200f,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 3f,
            Color = color,
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        container.AddChild(wind);
        wind.GlobalPosition = view.GetCenter();
        wind.CreateTween().TweenProperty(wind, "modulate:a", 1f, 0.3f);
        return wind;
    }

    // ── Defect: his cast's explosion launches the Architect; his orbs pinball him around, each in its own element; once
    // he's down, the Defect rushes in, freezes on his punch and electrocutes him for 2s ──

    /// <summary>The electrocution's hits (over its 2s).</summary>
    private const int DefectShockHits = 10;

    // Measured on its "attack" animation (1.5s): the punch lands, and later its claw shows again, arm still out
    private const float DefectPunchTime = 0.3f;
    private const float DefectClawTime = 0.9f;

    /// <summary>Its claw at that moment, from its feet (its visuals at scale 1).</summary>
    private static readonly Vector2 DefectReach = new(189f, -193f);

    /// <summary>The Architect's angle in its claw: hanging by the throat, feet trailing behind him.</summary>
    private const float DefectGrabAngle = -0.87f;

    private static readonly string[] ShockedBones = ["head", "body_upper", "cog", "cog4", "leg_lower_b", "foot1_b", "hand_f", "arm_lower_f"];

    private static readonly Color Electric = new(0.55f, 0.85f, 1f);

    /// <summary>The base game's orbs, with their element's color and hit effect.</summary>
    private static List<(OrbModel Orb, Color Color, string Vfx)> DefectOrbs()
    {
        var orbs = new List<(OrbModel, Color, string)>();
        void Add<T>(Color color, string vfx) where T : OrbModel
        {
            try { orbs.Add((ModelDb.Orb<T>(), color, vfx)); }
            catch (Exception) { /* not in this version */ }
        }
        Add<LightningOrb>(new Color(1f, 0.92f, 0.35f), "vfx/vfx_attack_lightning");
        Add<FrostOrb>(new Color(0.6f, 0.92f, 1f), "vfx/vfx_starry_impact");
        Add<DarkOrb>(Purple, "vfx/vfx_heavy_blunt");
        Add<PlasmaOrb>(new Color(1f, 0.5f, 0.8f), "vfx/vfx_starry_impact");
        Add<GlassOrb>(new Color(0.85f, 1f, 0.95f), "vfx/vfx_attack_slash");
        return orbs;
    }

    private static async Task Defect(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        var kinds = DefectOrbs();
        var orbs = kinds.Select(k => RealOrb(k.Orb, actor.Center)).ToList();
        var architect = ArchitectVisuals(ctx);
        var start = architect?.GlobalPosition ?? ctx.ArchitectFeet;
        var offset = ctx.ArchitectCenter - start;
        var view = ctx.Viewport;
        var size = ctx.ArchitectBounds.Size;
        // Where his feet can go while he's in the air and on screen
        var min = view.Position + new Vector2(size.X * 0.6f, size.Y * 1.05f);
        var max = new Vector2(view.End.X - size.X * 0.6f, Math.Max(min.Y, start.Y - size.Y * 0.3f));
        MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry? held = null;
        ColorRect? white = null;
        var z = actor.Visuals.ZIndex;
        try
        {
            // His orbs spread around him as he casts...
            actor.Anim("Cast");
            await Circle(orbs.OfType<Node2D>().ToList(), () => actor.Center, actor.Bounds.Size.X * 0.8f, 0.45f, 0.35f, travel: 0.15f);
            // ...and the explosion launches the Architect forwards, into the air
            Flash(ctx.ArchitectCenter, Electric, 340f, 0.35f);
            Splash(ctx.ArchitectCenter, Electric, 2f, 50);
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
            var pos = new Vector2(Mathf.Lerp(start.X, view.GetCenter().X, 0.6f), Mathf.Lerp(min.Y, max.Y, 0.5f)).Clamp(min, max);
            var previous = start;
            var flight = 0.3f;
            Fly(architect, pos, flight, -0.8f);
            // Pinball: each orb swoops in head-on as he flies, bursts in its element and sends him somewhere else
            for (var i = 0; i < kinds.Count; i++)
            {
                Swoop(orbs[i], pos + offset, previous, flight);
                await W(flight);
                var (_, color, vfx) = kinds[i];
                var at = pos + offset;
                Evoke(orbs[i], at);
                FadeOutAndFree(orbs[i], 0.12f);
                orbs[i] = null;
                Flash(at, color, 260f, 0.25f);
                Splash(at, color, 1.4f, 36);
                Hit(ctx, hits, vfx);
                if (i == kinds.Count - 1) break;
                var r = (float)ctx.Cosmetic.NextDouble();
                var next = new Vector2(pos.X < view.GetCenter().X ? Mathf.Lerp(view.GetCenter().X, max.X, r) : Mathf.Lerp(min.X, view.GetCenter().X, r),
                    Mathf.Lerp(min.Y, max.Y, (float)ctx.Cosmetic.NextDouble()));
                flight = Math.Clamp(pos.DistanceTo(next) / 2600f, 0.16f, 0.28f);
                Fly(architect, next, flight, i % 2 == 0 ? 1.1f : -1.1f);
                previous = pos;
                pos = next;
            }
            // Back down to the ground, upright
            await W(0.12f);
            if (architect != null)
            {
                var fall = architect.CreateTween().SetParallel();
                fall.TweenProperty(architect, "global_position", start, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                fall.TweenProperty(architect, "rotation", Mathf.Round(architect.Rotation / Mathf.Tau) * Mathf.Tau, 0.3f);
            }
            await W(0.3f);
            if (architect != null) architect.Rotation = 0f;
            NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
            Splash(start, new Color(0.6f, 0.6f, 0.65f), 1.3f, 40);
            await W(0.15f);
            // The Defect rushes in and grabs him by the throat: hanging from its claw, feet trailing, 2s of electrocution
            var unit = Math.Abs(actor.Visuals.GetGlobalTransform().Scale.X);
            var throat = BonePoint(architect, "neck") ?? ctx.ArchitectCenter;
            actor.Visuals.ZIndex = z + 5;
            actor.MoveTo(new Vector2(throat.X - DefectReach.X * unit, start.Y), 0.16f, Tween.TransitionType.Expo, Tween.EaseType.In);
            await W(0.16f);
            held = await ReachAndHold(actor);
            SpineShadow(architect, false);
            // Once, while it shows: its bones can't be trusted while it's hidden (impact frames), and it's frozen anyway
            var claw = BonePoint(actor.Visuals, "middle_1r") ?? actor.Visuals.GlobalPosition + DefectReach * unit;
            // Where he has to be (feet) for his throat to be in the claw, whatever his hurt animation does to it
            void Grip(Vector2 tremble)
            {
                if (architect == null || !GodotObject.IsInstanceValid(architect)) return;
                var neck = BonePoint(architect, "neck") ?? architect.GlobalPosition + (throat - start).Rotated(architect.Rotation);
                architect.GlobalPosition += claw - neck + tremble;
            }
            if (architect != null) architect.Rotation = DefectGrabAngle;
            RefreshSpine(architect);
            Grip(Vector2.Zero);
            // One shock per phase, every other one an impact frame: white screen, nothing but his black silhouette.
            // (0.2s each: 2.5 flashes a second, kept under the 3 that are a risk for photosensitive players.)
            const float phase = 0.2f;
            const int ticks = 4;
            for (var shock = 0; shock < DefectShockHits; shock++)
            {
                var impact = shock % 2 == 0;
                if (impact)
                {
                    white = Screen(Colors.White, behindCreatures: true, fadeIn: 0f);
                    Isolate(ctx, [], actors, BlackSilhouette);
                }
                ShowFront(!impact);
                if (architect != null) architect.Modulate = Colors.White;
                Hit(ctx, hits, "vfx/vfx_attack_lightning", big: shock == DefectShockHits - 1);
                for (var t = 0; t < ticks; t++)
                {
                    Grip(new Vector2((float)(ctx.Cosmetic.NextDouble() - 0.5) * 16f, (float)(ctx.Cosmetic.NextDouble() - 0.5) * 8f));
                    if (!impact)
                    {
                        var target = BonePoint(architect, ShockedBones[ctx.Cosmetic.Next(ShockedBones.Length)]) ?? ctx.ArchitectCenter;
                        Bolt(claw, target, Electric, ctx.Cosmetic);
                        Bolt(claw, target, Colors.White, ctx.Cosmetic, 2f);
                        Flash(target, Electric, 120f, 0.1f);
                        if (architect != null) architect.Modulate = t % 2 == 0 ? new Color(0.6f, 0.85f, 1.6f) : Colors.White;
                    }
                    await W(phase / ticks);
                }
                if (!impact) continue;
                EndIsolate();
                white?.QueueFree();
                white = null;
            }
            // Let go: he drops back on his feet
            if (held != null) held.SetTimeScale(1f);
            held = null;
            if (architect != null)
            {
                architect.Modulate = Colors.White;
                var drop = architect.CreateTween().SetParallel();
                drop.TweenProperty(architect, "global_position", start, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                drop.TweenProperty(architect, "rotation", 0f, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            }
            await W(0.25f);
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
            Splash(start, new Color(0.6f, 0.6f, 0.65f), 1.1f, 30);
        }
        finally
        {
            foreach (var orb in orbs) FadeOutAndFree(orb, 0.2f);
            EndIsolate();
            if (white != null && GodotObject.IsInstanceValid(white)) white.QueueFree();
            ShowFront(true);
            if (actor.IsValid) actor.Visuals.ZIndex = z;
            if (architect != null && GodotObject.IsInstanceValid(architect))
            {
                architect.Modulate = Colors.White;
                architect.Rotation = 0f;
                architect.GlobalPosition = start;
                SpineShadow(architect, true);
            }
            held?.SetTimeScale(1f);
        }
        await W(0.25f);
        actor.ReturnHome(0.35f);
        await W(0.35f);
    }

    /// <summary>The Architect sent flying to <paramref name="to"/> (his feet), spinning.</summary>
    private static void Fly(Node2D? architect, Vector2 to, float time, float spin)
    {
        if (architect == null || !GodotObject.IsInstanceValid(architect)) return;
        var tween = architect.CreateTween().SetParallel();
        tween.TweenProperty(architect, "global_position", to, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(architect, "rotation", architect.Rotation + spin, time);
    }

    /// <summary>An orb curving in to <paramref name="target"/>, meeting head-on what comes from <paramref name="from"/>.</summary>
    private static void Swoop(Node2D? orb, Vector2 target, Vector2 from, float time)
    {
        if (orb == null || !GodotObject.IsInstanceValid(orb)) return;
        var start = orb.GlobalPosition;
        var heading = target - from;
        var bend = target + (heading.LengthSquared() > 1f ? heading.Normalized() : Vector2.Right) * 380f;
        orb.CreateTween().TweenMethod(Callable.From<float>(t =>
        {
            if (!GodotObject.IsInstanceValid(orb)) return;
            t *= t;
            orb.GlobalPosition = start.Lerp(bend, t).Lerp(bend.Lerp(target, t), t);
        }), 0f, 1f, time);
    }

    /// <summary>
    /// The Defect's attack animation: the punch (<see cref="DefectPunchTime"/>), then frozen with its arm still out and its
    /// claw showing (<see cref="DefectClawTime"/>), until the returned entry's speed is put back. Without Spine: the plain
    /// attack, and null.
    /// </summary>
    private static async Task<MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry?> ReachAndHold(FinaleActor actor)
    {
        if (!actor.IsValid || actor.Visuals.SpineBody is not { } spine || !spine.HasAnimation("attack"))
        {
            actor.Anim("Attack");
            await W(0.12f);
            return null;
        }
        var state = spine.GetAnimationState();
        state.SetAnimation("attack", false);
        state.AddAnimation("idle_loop");
        if (state.GetCurrent(0) is not { } entry) return null;
        await W(DefectPunchTime);
        entry.SetTrackTime(DefectClawTime);
        entry.SetTimeScale(0f);
        RefreshSpine(actor.Visuals);
        return entry;
    }

    /// <summary>Where one of a creature's Spine bones is right now (global). Null without it.</summary>
    private static Vector2? BonePoint(NCreatureVisuals? visuals, string bone)
    {
        if (visuals == null || !GodotObject.IsInstanceValid(visuals)) return null;
        try { return visuals.SpineBody?.GetGlobalBoneTransform(bone)?.Origin; }
        catch (Exception) { return null; }
    }

    /// <summary>Shows or hides everything drawn in front of the creatures (damage numbers, sparks, bolts).</summary>
    private static void ShowFront(bool shown)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is { } front && GodotObject.IsInstanceValid(front)) front.Visible = shown;
    }

    /// <summary>A jagged lightning bolt between two points, flickering out at once.</summary>
    private static void Bolt(Vector2 from, Vector2 to, Color color, Random rng, float width = 6f)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        var bolt = new Line2D { Width = width, DefaultColor = color, ZIndex = MistZ + 20, JointMode = Line2D.LineJointMode.Sharp };
        var normal = (to - from).Orthogonal().Normalized();
        const int segments = 9;
        for (var i = 0; i <= segments; i++)
        {
            var sway = i == 0 || i == segments ? 0f : (float)(rng.NextDouble() - 0.5) * 60f;
            bolt.AddPoint((to - from) * (i / (float)segments) + normal * sway);
        }
        container.AddChild(bolt);
        bolt.GlobalPosition = from;
        var tween = bolt.CreateTween();
        tween.TweenProperty(bolt, "modulate:a", 0f, 0.14f);
        tween.TweenCallback(Callable.From(bolt.QueueFree));
    }

    /// <summary>Nodes circling a point (that may move); with <paramref name="travel"/>, they get there first.</summary>
    private static async Task Circle(List<Node2D> nodes, Func<Vector2> center, float radius, float time, float turns, float travel = 0f)
    {
        const float step = 0.03f;
        var elapsed = 0f;
        var starts = nodes.Select(s => GodotObject.IsInstanceValid(s) ? s.GlobalPosition : Vector2.Zero).ToList();
        while (elapsed < time + travel)
        {
            var c = center();
            for (var i = 0; i < nodes.Count; i++)
            {
                if (!GodotObject.IsInstanceValid(nodes[i])) continue;
                var angle = Mathf.Tau * (i / (float)nodes.Count + turns * elapsed / Math.Max(0.01f, time + travel));
                var target = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * radius;
                var t = travel > 0 ? Math.Min(1f, elapsed / travel) : 1f;
                nodes[i].GlobalPosition = starts[i].Lerp(target, t * t * (3f - 2f * t));
            }
            await W(step);
            elapsed += step;
        }
    }

    // ── Regent: flies to the middle of the screen, casts; a volley of minions, then his attack and the hyperbeam ──
    private static async Task Regent(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var middle = new Vector2(ctx.Viewport.GetCenter().X, actor.Home.Y - 160f);
        actor.MoveTo(middle, 0.6f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
        await W(0.6f);
        actor.Anim("Cast");
        await W(0.3f);
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        for (var i = 0; i < 6; i++)
        {
            if (container != null) container.AddChildSafely(NMinionDiveBombVfx.Create(actor.Center, ctx.ArchitectFeet));
            await W(0.12f);
        }
        await W(0.3f);
        for (var i = 0; i < 4; i++)
        {
            Hit(ctx, hits, "vfx/vfx_starry_impact");
            await W(0.1f);
        }
        actor.Anim("Attack");
        if (container != null) container.AddChildSafely(NHyperbeamVfx.Create(actor.Center, ctx.ArchitectCenter));
        await W(NHyperbeamVfx.hyperbeamAnticipationDuration + 0.1f);
        Hit(ctx, hits, "vfx/vfx_attack_lightning");
        await W(0.3f);
        Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
        await W(0.5f);
        actor.ReturnHome(0.5f);
        await W(0.5f);
    }

    // ── Necrobinder: one long, slow cast as Osty powers up. He appears behind the Architect, turned on his side so his slam
    // lands on him: all the way to the left; then the same from the left: to the center; from above: squished flat. The
    // Architect grows back just in time for a last fist, with a run-up ──

    /// <summary>How long her one slowed-down cast lasts (Osty powers up over all of it).</summary>
    private const float NecroCastTime = 3f;

    /// <summary>Osty's fist, across, once powered up: this much of the Architect's height.</summary>
    private const float OstyFistSize = 0.7f;

    /// <summary>The Architect's height once squished (a fraction of his own).</summary>
    private const float NecroSquash = 0.06f;

    private static readonly Color OstyBlue = new(0.3f, 0.7f, 1f);

    // Measured on his "attack" animation (1s: he leaps, clenches, slams, opens up again), for his visuals at scale 1, not
    // turned: the middle of the fist's underside, i.e. what lands on the ground (or on the Architect).
    private const float OstyClenchedTime = 0.28f;
    private const float OstySlamTime = 1f / 3f;
    private const float OstyLandedTime = 0.3667f;
    private static readonly Vector2 OstyFistUp = new(100f, -226f);
    private static readonly Vector2 OstyFistDown = new(102f, 8f);
    private const float OstyFistWidth = 111f;
    private const float OstyFistLength = 143f;

    private static async Task Necrobinder(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        var (osty, spawned) = OstyVisuals(actor);
        if (osty == null)
        {
            await Generic(ctx, actor, hits);
            return;
        }
        var scale = osty.Scale;
        var rotation = osty.Rotation;
        var modulate = osty.Modulate;
        var z = osty.ZIndex;
        if (spawned)
        {
            osty.GlobalPosition = actor.Home + new Vector2(actor.Bounds.Size.X * 0.7f, 0f);
            osty.Modulate = new Color(modulate, 0f);
            osty.CreateTween().TweenProperty(osty, "modulate:a", 1f, 0.2f);
        }
        var home = osty.Position;
        var architect = ArchitectVisuals(ctx);
        var architectScale = architect?.Scale ?? Vector2.One;
        var start = architect?.GlobalPosition ?? ctx.ArchitectFeet;
        var view = ctx.Viewport;
        var bounds = ctx.ArchitectBounds;
        var size = bounds.Size;
        // The middle of his body (his bounds also hold his spear and his cape), and how far it is from his feet
        var body = bounds.Position + new Vector2(size.X * 0.62f, size.Y * 0.52f);
        var offset = body - start;
        // Osty's full size, whatever size he is now (he grows with his HP), in his own scale and on screen
        var unit = (osty.GetParent() as CanvasItem)?.GetGlobalTransform().Scale.X ?? 1f;
        if (unit <= 0.001f) unit = 1f;
        var big = Math.Max(size.Y * OstyFistSize / (OstyFistWidth * unit), scale.Y * 1.5f);
        var fist = OstyFistLength * big * unit;
        MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry? cast = null;
        try
        {
            // Her cast, once and slowly, as he powers up: bigger and bigger, drawing in more and more energy
            cast = SlowCast(actor, NecroCastTime);
            osty.CreateTween().TweenProperty(osty, "scale", new Vector2(big, big), NecroCastTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            const int pulses = 10;
            for (var i = 0; i < pulses; i++)
            {
                var center = osty.GlobalPosition + new Vector2(-15f, -109f) * osty.Scale.Y * unit;
                var power = (i + 1) / (float)pulses;
                SpeedBurst(center, OstyBlue);
                Flash(center, new Color(OstyBlue, 0.3f + 0.4f * power), 300f + 500f * power, 0.35f);
                NGame.Instance?.ScreenShake(i < pulses * 0.7f ? ShakeStrength.Weak : ShakeStrength.Medium, ShakeDuration.Short);
                await W(NecroCastTime / pulses);
            }
            await OstyVanish(osty);
            osty.ZIndex = z + 5;
            SpineShadow(osty, false);

            // Behind the Architect, turned so the ground he slams is the Architect: all the way to the left
            PlaceOsty(osty, OstyFistDown, body + new Vector2(size.X * 0.1f, 0f), big, unit, Mathf.Pi / 2f, false);
            SpineAnim(osty, "idle_loop");
            OstyAppear(osty, body + new Vector2(fist * 0.6f, -fist * 0.65f));
            await W(0.3f);
            OstyAttack(osty);
            await W(OstySlamTime);
            OstyImpact(ctx, hits, body, new Vector2(-1f, 0f));
            // Room is left between him and the edge for Osty to be seen there
            var left = new Vector2(Math.Min(view.Position.X + size.X * 0.2f + fist * 0.75f, view.GetCenter().X - size.X * 0.3f), body.Y);
            Knock(architect, offset, left, -0.45f, 0.45f);
            await W(0.2f);
            await OstyVanish(osty);

            // Mirrored, on the left: to the center
            PlaceOsty(osty, OstyFistDown, left - new Vector2(size.X * 0.1f, 0f), big, unit, -Mathf.Pi / 2f, true);
            SpineAnim(osty, "idle_loop");
            OstyAppear(osty, left + new Vector2(-fist * 0.6f, -fist * 0.65f));
            await W(0.1f);
            OstyAttack(osty);
            await W(OstySlamTime);
            OstyImpact(ctx, hits, left, new Vector2(1f, 0f));
            var middle = new Vector2(view.GetCenter().X, body.Y);
            Knock(architect, offset, middle, 0.35f, 0.4f);
            await W(0.2f);
            await OstyVanish(osty);
            await W(0.1f);

            // From above, fist already clenched: squished into the ground
            Knock(architect, offset, middle, 0f, 0.15f);
            var ground = new Vector2(middle.X, start.Y);
            var above = new Vector2(middle.X, Math.Min(view.Position.Y + fist * 0.75f, bounds.Position.Y));
            PlaceOsty(osty, OstyFistUp, above, big, unit, 0f, false);
            var entry = OstyAttack(osty, clenched: true);
            OstyAppear(osty, above - new Vector2(0f, fist * 0.5f));
            await W(0.35f);
            const float drop = 0.14f;
            osty.CreateTween().TweenProperty(osty, "global_position", osty.GlobalPosition + ground - above, drop)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await W(drop * 0.7f);
            // The fist is at his head: he goes down with it
            var flat = new Vector2(architectScale.X * 1.6f, architectScale.Y * NecroSquash);
            architect?.CreateTween().TweenProperty(architect, "scale", flat, drop * 0.3f);
            await W(drop * 0.3f);
            PlaceOsty(osty, OstyFistDown, ground, big, unit, 0f, false);
            OstyLand(osty, entry);
            SfxCmd.Play(Osty.ostyAttackSfx);
            Flash(ground, Colors.White, 500f, 0.25f);
            Splash(ground, new Color(0.6f, 0.6f, 0.65f), 2f, 60);
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
            await W(0.3f);
            await OstyVanish(osty);
            // Flat as a pancake, for a moment
            await W(0.35f);

            // On his left, fist clenched; he backs up for momentum as the Architect grows back...
            var contact = middle - new Vector2(size.X * 0.1f, 0f);
            var near = contact - new Vector2(size.X * 0.25f, 0f);
            var far = near - new Vector2(Math.Max(0f, Math.Min(fist * 0.9f, near.X - view.Position.X - fist * 0.4f)), 0f);
            PlaceOsty(osty, OstyFistUp, near, big, unit, -Mathf.Pi / 2f, true);
            entry = OstyAttack(osty, clenched: true);
            OstyAppear(osty, near - new Vector2(fist * 0.5f, 0f));
            await W(0.25f);
            const float windUp = 0.55f;
            osty.CreateTween().TweenProperty(osty, "global_position", osty.GlobalPosition + far - near, windUp)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            await W(windUp - 0.4f);
            architect?.CreateTween().TweenProperty(architect, "scale", architectScale, 0.45f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
            await W(0.4f);
            // ...and smashes into him the moment he's whole again
            const float rush = 0.1f;
            osty.CreateTween().TweenProperty(osty, "global_position", osty.GlobalPosition + contact - far, rush)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await W(rush);
            PlaceOsty(osty, OstyFistDown, contact, big, unit, -Mathf.Pi / 2f, true);
            OstyLand(osty, entry);
            if (architect != null) architect.Scale = architectScale;
            SfxCmd.Play(Osty.ostyAttackSfx);
            Splash(middle, OstyBlue, 2.4f, 70);
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
            ImpactFrame(actors, spawned ? osty : null);
            // He slides all the way back to his spot, kicking up dust; the slow motion covers the first part
            const float slide = 1.1f;
            Slide(architect, start, slide);
            await SlowMo(1.1f, 0.15f);
            await W(0.3f);
            await OstyVanish(osty);
            await W(slide - 1.1f * 0.15f - 0.3f - 0.12f);
            StandUp(architect, start);
            await W(0.25f);
        }
        finally
        {
            try { cast?.SetTimeScale(1f); }
            catch (Exception) { /* already over */ }
            if (architect != null && GodotObject.IsInstanceValid(architect))
            {
                architect.Scale = architectScale;
                architect.Rotation = 0f;
                architect.GlobalPosition = start;
                SpineShadow(architect, true);
            }
            if (GodotObject.IsInstanceValid(osty))
            {
                if (spawned)
                {
                    osty.QueueFree();
                }
                else
                {
                    // Back at her side, as he was
                    osty.Rotation = rotation;
                    osty.Scale = scale;
                    osty.Position = home;
                    osty.ZIndex = z;
                    SpineShadow(osty, true);
                    SpineAnim(osty, "idle_loop");
                    osty.Modulate = new Color(modulate, 0f);
                    osty.CreateTween().TweenProperty(osty, "modulate:a", modulate.A, 0.2f);
                }
            }
        }
        await W(0.2f);
    }

    /// <summary>
    /// Turns Osty and puts him where his fist (<paramref name="fist"/>, see <see cref="OstyFistUp"/>) is at
    /// <paramref name="at"/>. He slams downwards: turned by +90° he slams to the left, by -90° to the right.
    /// </summary>
    private static void PlaceOsty(NCreatureVisuals osty, Vector2 fist, Vector2 at, float scale, float unit, float rotation, bool mirrored)
    {
        if (!GodotObject.IsInstanceValid(osty)) return;
        osty.Rotation = rotation;
        osty.Scale = new Vector2(mirrored ? -scale : scale, scale);
        osty.GlobalPosition = at - (new Vector2(mirrored ? -fist.X : fist.X, fist.Y) * scale * unit).Rotated(rotation);
    }

    /// <summary>
    /// His attack animation from the start; or <paramref name="clenched"/>: held on the raised fist, until
    /// <see cref="OstyLand"/>. Null without Spine.
    /// </summary>
    private static MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry? OstyAttack(NCreatureVisuals osty, bool clenched = false)
    {
        if (!GodotObject.IsInstanceValid(osty)) return null;
        if (osty.SpineBody is not { } spine || !spine.HasAnimation("attack"))
        {
            SpineAnim(osty, "attack");
            return null;
        }
        var state = spine.GetAnimationState();
        state.SetAnimation("attack", false);
        state.AddAnimation("idle_loop");
        if (state.GetCurrent(0) is not { } entry) return null;
        entry.SetMixDuration(0f);
        if (clenched)
        {
            entry.SetTrackTime(OstyClenchedTime);
            entry.SetTimeScale(0f);
        }
        RefreshSpine(osty);
        return entry;
    }

    /// <summary>The held fist has landed: the animation goes on from there (its shockwave first).</summary>
    private static void OstyLand(NCreatureVisuals osty, MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry? entry)
    {
        if (entry == null) return;
        entry.SetTrackTime(OstyLandedTime);
        entry.SetTimeScale(1f);
        RefreshSpine(osty);
    }

    /// <summary>Poses the skeleton right now, so a new pose and a new position show on the same frame.</summary>
    private static void RefreshSpine(NCreatureVisuals? visuals)
    {
        if (visuals?.SpineBody?.BoundObject is { } sprite && sprite.HasMethod("update_skeleton")) sprite.Call("update_skeleton", 0f);
    }

    /// <summary>Osty's or the Architect's shadow on the ground, part of their skeleton: hidden while they're turned or in the air.</summary>
    private static void SpineShadow(NCreatureVisuals? visuals, bool shown)
    {
        try
        {
            if (visuals != null && GodotObject.IsInstanceValid(visuals) && visuals.SpineBody?.GetSkeleton()?.BoundObject is { } skeleton && skeleton.HasMethod("set_attachment"))
            {
                skeleton.Call("set_attachment", "shadow", shown ? "shadow" : "");
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: shadow: {e.Message}");
        }
    }

    private static async Task OstyVanish(NCreatureVisuals osty)
    {
        if (GodotObject.IsInstanceValid(osty)) osty.CreateTween().TweenProperty(osty, "modulate:a", 0f, 0.1f);
        await W(0.12f);
    }

    private static void OstyAppear(NCreatureVisuals osty, Vector2 center)
    {
        if (GodotObject.IsInstanceValid(osty)) osty.CreateTween().TweenProperty(osty, "modulate:a", 1f, 0.06f);
        SpeedBurst(center, OstyBlue);
        Flash(center, OstyBlue, 450f, 0.25f);
    }

    /// <summary>One of his slams on the Architect's side, sending him <paramref name="towards"/>.</summary>
    private static void OstyImpact(FinaleContext ctx, FinaleHits hits, Vector2 body, Vector2 towards)
    {
        SfxCmd.Play(Osty.ostyAttackSfx);
        var at = body - towards * ctx.ArchitectBounds.Size.X * 0.1f;
        Flash(at, Colors.White, 420f, 0.25f);
        Splash(at, OstyBlue, 1.8f, 50);
        Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
    }

    /// <summary>
    /// The Architect sent flying until the middle of his body is at <paramref name="to"/>, turned by
    /// <paramref name="rotation"/> around it (<paramref name="offset"/>: from his feet to it, upright).
    /// </summary>
    private static void Knock(Node2D? architect, Vector2 offset, Vector2 to, float rotation, float time)
    {
        if (architect == null || !GodotObject.IsInstanceValid(architect)) return;
        var turned = architect.Rotation;
        var from = architect.GlobalPosition + offset.Rotated(turned);
        architect.CreateTween().TweenMethod(Callable.From<float>(t =>
        {
            if (!GodotObject.IsInstanceValid(architect)) return;
            var angle = Mathf.Lerp(turned, rotation, t);
            architect.Rotation = angle;
            architect.GlobalPosition = from.Lerp(to, t) - offset.Rotated(angle);
        }), 0f, 1f, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private static readonly Color SlideDust = new(0.62f, 0.57f, 0.52f);

    /// <summary>He hovers a bit above his feet's spot: how much lower he is while he slides (his visuals at scale 1).</summary>
    private const float SlideDrop = 45f;

    /// <summary>
    /// The Architect sliding across the floor from where he is to <paramref name="to"/> (his feet), slower and slower, thrown
    /// back by the blow and straightening up, with dust trailing below him. <see cref="StandUp"/> ends it.
    /// </summary>
    private static void Slide(NCreatureVisuals? architect, Vector2 to, float time)
    {
        if (architect == null || !GodotObject.IsInstanceValid(architect)) return;
        var from = architect.GlobalPosition;
        var turned = architect.Rotation;
        var unit = Math.Abs(architect.GetGlobalTransform().Scale.X);
        var way = to.X < from.X ? -1f : 1f;
        var drop = SlideDrop * unit;
        SpineShadow(architect, false);
        var dust = Dust(from, way, unit);
        architect.CreateTween().TweenMethod(Callable.From<float>(t =>
        {
            if (!GodotObject.IsInstanceValid(architect)) return;
            var down = Math.Min(1f, t * 10f);
            var x = Mathf.Lerp(from.X, to.X, 1f - (1f - t) * (1f - t));
            architect.Rotation = Mathf.Lerp(turned, way * 0.4f * (1f - t), down);
            architect.GlobalPosition = new Vector2(x, Mathf.Lerp(from.Y, to.Y + drop, down));
            if (dust == null || !GodotObject.IsInstanceValid(dust)) return;
            dust.GlobalPosition = new Vector2(x, to.Y);
            // Less and less as he slows down
            dust.InitialVelocityMax = (60f + 260f * (1f - t)) * unit;
            if (t > 0.85f) dust.Emitting = false;
        }), 0f, 1f, time);
        if (dust == null) return;
        var timer = dust.GetTree().CreateTimer(time + dust.Lifetime + 0.2);
        timer.Timeout += () => { if (GodotObject.IsInstanceValid(dust)) dust.QueueFree(); };
    }

    /// <summary>After a <see cref="Slide"/>: hovering at his spot again, with his shadow.</summary>
    private static void StandUp(NCreatureVisuals? architect, Vector2 at)
    {
        if (architect == null || !GodotObject.IsInstanceValid(architect)) return;
        SpineShadow(architect, true);
        var tween = architect.CreateTween().SetParallel();
        tween.TweenProperty(architect, "global_position", at, 0.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(architect, "rotation", 0f, 0.2f);
    }

    /// <summary>Clouds of dust puffing up from the floor, left behind as their source moves <paramref name="way"/> (1: right).</summary>
    private static CpuParticles2D? Dust(Vector2 at, float way, float unit)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var grow = new Curve();
        grow.AddPoint(new Vector2(0f, 0.35f));
        grow.AddPoint(new Vector2(1f, 1f));
        var dust = new CpuParticles2D
        {
            Texture = FinaleFx.Glow,
            LocalCoords = false,
            Amount = 70,
            Lifetime = 0.8,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(70f, 6f) * unit,
            // Up and back, against his slide
            Direction = new Vector2(-way, -0.7f),
            Spread = 35f,
            Gravity = new Vector2(0f, -60f),
            InitialVelocityMin = 40f * unit,
            InitialVelocityMax = 320f * unit,
            DampingMin = 120f,
            DampingMax = 220f,
            ScaleAmountMin = 0.5f * unit,
            ScaleAmountMax = 1.3f * unit,
            ScaleAmountCurve = grow,
            Color = SlideDust,
            ColorRamp = new Gradient { Offsets = [0f, 0.25f, 1f], Colors = [new Color(1f, 1f, 1f, 0.75f), new Color(1f, 1f, 1f, 0.5f), new Color(1f, 1f, 1f, 0f)] },
        };
        container.AddChild(dust);
        dust.GlobalPosition = at;
        return dust;
    }

    /// <summary>
    /// Energy Bomb's impact frame, with the finale's extra bodies in it too (it only knows the room's creatures):
    /// the spawned actors, and <paramref name="extra"/>.
    /// </summary>
    private static void ImpactFrame(IEnumerable<FinaleActor> actors, NCreatureVisuals? extra)
    {
        var bodies = actors.Where(a => a.Spawned && a.IsValid).Select(a => a.Visuals).Append(extra)
            .Select(v => v != null && GodotObject.IsInstanceValid(v) ? v.SpineBody?.BoundObject : null).OfType<Node>().ToList();
        foreach (var node in bodies) node.Call("set_normal_material", CreatureLook.Silhouette);
        ShionVfx.PlayImpactFrame();
        if (bodies.Count == 0) return;
        // As long as the impact frame itself: real time, slow motion or not
        var timer = bodies[0].GetTree().CreateTimer(ShionVfx.ImpactFrameTime, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        timer.Timeout += () =>
        {
            foreach (var node in bodies.Where(GodotObject.IsInstanceValid)) node.Call("set_normal_material", new Variant());
        };
    }

    /// <summary>
    /// Her cast animation played once, slowed so it lasts <paramref name="time"/>; the entry is returned so its speed can be
    /// put back. Without Spine: the plain cast, and null.
    /// </summary>
    private static MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaTrackEntry? SlowCast(FinaleActor actor, float time)
    {
        if (!actor.IsValid || actor.Visuals.SpineBody is not { } spine || !spine.HasAnimation("cast"))
        {
            actor.Anim("Cast");
            return null;
        }
        var state = spine.GetAnimationState();
        state.SetAnimation("cast", false);
        state.AddAnimation("idle_loop");
        if (state.GetCurrent(0) is not { } entry) return null;
        entry.SetTimeScale(Math.Max(0.05f, entry.GetAnimationDuration() / time));
        return entry;
    }

    private static void SpineAnim(NCreatureVisuals visuals, string name)
    {
        if (!GodotObject.IsInstanceValid(visuals)) return;
        try
        {
            if (visuals.SpineBody is { } spine)
            {
                FinaleActor.SafeSpine(spine, name);
                spine.GetAnimationState().AddAnimation("idle_loop");
            }
            else
            {
                CustomAnimation.PlayCustomAnimation(visuals, name == "attack" ? "Attack" : name, name);
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: {name} on Osty: {e.Message}");
        }
    }

    private static (NCreatureVisuals? Node, bool Spawned) OstyVisuals(FinaleActor actor)
    {
        if (!actor.Spawned && actor.Player?.Osty is { IsDead: false } osty && osty.GetCreatureNode() is { } node && GodotObject.IsInstanceValid(node.Visuals))
        {
            return (node.Visuals, false);
        }
        if (actor.Visuals.GetParent() is not { } container) return (null, false);
        try
        {
            var visuals = ModelDb.Monster<Osty>().CreateVisuals();
            container.AddChild(visuals);
            visuals.Scale = actor.Visuals.Scale;
            if (visuals.SpineBody is { } spine) FinaleActor.SafeSpine(spine, "idle_loop", loop: true);
            return (visuals, true);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Osty visuals: {e.Message}");
            return (null, false);
        }
    }

    // ── Shion: afterimage dash; 5 times he flies into the screen's edge, bounces back to the middle, and she's there
    // (instant transmission) to send him flying again; then 10 energy blasts ──
    private static readonly Color ShionBlue = new(0.4f, 0.75f, 1f);

    private static async Task Shion(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var trail = Afterimages(actor, ShionBlue);
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.14f, Tween.TransitionType.Expo, Tween.EaseType.In);
        await W(0.14f);
        actor.Anim("Attack");
        Hit(ctx, hits, "vfx/vfx_heavy_blunt");
        var architect = ArchitectVisuals(ctx);
        var start = architect?.GlobalPosition ?? ctx.ArchitectFeet;
        var view = ctx.Viewport;
        var size = ctx.ArchitectBounds.Size;
        // Where his feet can go while he stays on screen
        var min = view.Position + new Vector2(size.X * 0.6f, size.Y * 1.05f);
        var max = view.End - new Vector2(size.X * 0.6f, 20f);
        var pos = start;
        var dir = new Vector2(1f, -0.35f).Normalized();
        // Where he's hit back from: around the middle of the screen (his body centered on it)
        var midY = Math.Clamp(view.GetCenter().Y + size.Y * 0.5f, min.Y, max.Y);
        SpeedBurst(actor.Center, ShionBlue);
        Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
        actor.Visuals.Visible = false;
        for (var i = 0; i < 5; i++)
        {
            // Sent flying into the edge of the screen...
            var edge = ToEdge(pos, dir, min, max);
            var time = Math.Clamp(pos.DistanceTo(edge) / 2800f, 0.1f, 0.22f);
            if (architect != null)
            {
                architect.CreateTween().TweenProperty(architect, "global_position", edge, time).SetTrans(Tween.TransitionType.Linear);
                architect.CreateTween().TweenProperty(architect, "rotation", architect.Rotation + (i % 2 == 0 ? 1f : -1f) * 0.9f, time);
            }
            await W(time);
            // ...he bounces off it, back towards the middle (rigged: straight there, never long)...
            Flash(ctx.ArchitectCenter, Colors.White, 180f, 0.15f);
            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
            var mid = new Vector2(view.GetCenter().X + (float)(ctx.Cosmetic.NextDouble() - 0.5) * view.Size.X * 0.2f,
                midY - (float)ctx.Cosmetic.NextDouble() * size.Y * 0.15f);
            var back = Math.Clamp(edge.DistanceTo(mid) / 2400f, 0.12f, 0.24f);
            if (architect != null)
            {
                architect.CreateTween().TweenProperty(architect, "global_position", mid, back).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                architect.CreateTween().TweenProperty(architect, "rotation", architect.Rotation - (i % 2 == 0 ? 1f : -1f) * 0.5f, back);
            }
            // ...and she appears in his way there
            var heading = (mid - edge).Normalized();
            var side = Math.Sign(heading.X) == 0 ? 1f : Math.Sign(heading.X);
            await W(back * 0.55f);
            actor.SnapTo(mid + new Vector2(side * size.X * 0.55f, size.Y * 0.1f));
            actor.Face(side < 0);
            actor.Visuals.Visible = true;
            SpeedBurst(actor.Center, ShionBlue);
            Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
            await W(back * 0.45f);
            actor.Anim("Attack");
            Hit(ctx, hits, i % 2 == 0 ? "vfx/vfx_attack_blunt" : "vfx/vfx_heavy_blunt");
            await W(0.08f);
            // Sent the way he came, at an angle; she vanishes again
            pos = mid;
            var angle = (float)(ctx.Cosmetic.NextDouble() * 1.2 - 0.6);
            dir = new Vector2(-side, 0f).Rotated(angle * -side);
            if (i == 2) dir = new Vector2(-side, -0.6f).Normalized();
            if (i < 4)
            {
                SpeedBurst(actor.Center, ShionBlue);
                actor.Visuals.Visible = false;
            }
        }
        // Back to where he was
        if (architect != null)
        {
            var back = architect.CreateTween().SetParallel();
            back.TweenProperty(architect, "global_position", start, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            back.TweenProperty(architect, "rotation", 0f, 0.3f);
        }
        SpeedBurst(actor.Center, ShionBlue);
        actor.Visuals.Visible = false;
        StopAfterimages(trail);
        await W(0.35f);
        // In front of him: 10 energy blasts, each one's recoil pushing her back to her place
        var front = ctx.InFrontOfArchitect(actor, 0.2f);
        actor.SnapTo(front);
        actor.Face(true);
        actor.Visuals.Visible = true;
        SpeedBurst(actor.Center, ShionBlue);
        Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
        await W(0.15f);
        for (var i = 0; i < 10; i++)
        {
            actor.PlayNamed("energy", "Energy");
            var travel = EnergyBlast.LaunchBetween(actor.Center, ctx.ArchitectCenter, speed: 2.5f, spiritBurst: i == 9);
            actor.MoveTo(front.Lerp(actor.Home, (i + 1) / 10f), 0.1f, Tween.TransitionType.Expo, Tween.EaseType.Out);
            await W(Math.Max(travel, 0.08f));
            Hit(ctx, hits, "vfx/vfx_starry_impact", ShionBlue, big: i == 9);
            await W(0.08f);
        }
        actor.ReturnHome(0.2f);
        await W(0.3f);
    }

    /// <summary>Where a straight flight from <paramref name="from"/> along <paramref name="dir"/> leaves the box.</summary>
    private static Vector2 ToEdge(Vector2 from, Vector2 dir, Vector2 min, Vector2 max)
    {
        var t = float.MaxValue;
        if (dir.X > 0.001f) t = Math.Min(t, (max.X - from.X) / dir.X);
        if (dir.X < -0.001f) t = Math.Min(t, (min.X - from.X) / dir.X);
        if (dir.Y > 0.001f) t = Math.Min(t, (max.Y - from.Y) / dir.Y);
        if (dir.Y < -0.001f) t = Math.Min(t, (min.Y - from.Y) / dir.Y);
        if (t == float.MaxValue || t < 60f) t = 60f;
        return from + dir * t;
    }

    // ── Seels: a hit sends him to the center; white, only silhouettes; his copies pierce him; then it all lands ──
    private static async Task Seels(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.14f, Tween.TransitionType.Expo, Tween.EaseType.In);
        await W(0.14f);
        actor.Anim("Attack");
        Hit(ctx, hits, "vfx/vfx_attack_slash");
        var architect = ArchitectVisuals(ctx);
        var center = new Vector2(ctx.Viewport.GetCenter().X, ctx.ArchitectFeet.Y - 60f);
        if (architect != null) architect.CreateTween().TweenProperty(architect, "global_position", center, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        await W(0.35f);
        // White; he's gone; only silhouettes
        var white = Screen(Colors.White, behindCreatures: true, fadeIn: 0f);
        Isolate(ctx, [actor], actors);
        actor.Visuals.Visible = false;
        await W(0.3f);
        var target = ctx.ArchitectCenter;
        var copies = new List<FinaleActor>();
        var container = actor.Visuals.GetParent();
        try
        {
            for (var i = 0; i < 6; i++)
            {
                var angle = (float)(Mathf.Pi * (i / 6.0) + ctx.Cosmetic.NextDouble() * 0.4);
                var dir = new Vector2(Mathf.Cos(angle), -Mathf.Abs(Mathf.Sin(angle)) * 0.5f).Normalized();
                var from = target - dir * 420f + new Vector2(0f, actor.Bounds.Size.Y * 0.5f);
                var to = target + dir * 420f + new Vector2(0f, actor.Bounds.Size.Y * 0.5f);
                if (container == null) break;
                if (FinaleActor.Spawn(actor.Character, container, from, actor.Visuals.Scale, actor.Anchor) is not { } copy) continue;
                copies.Add(copy);
                if (copy.Body is { } body) body.Material = CreatureLook.Silhouette;
                copy.Face(dir.X > 0);
                copy.Fade(1f, 0.05f);
                copy.Anim("Attack");
                await W(0.1f);
                copy.MoveTo(to, 0.12f, Tween.TransitionType.Expo, Tween.EaseType.In);
                Streak(target - dir * 300f, target + dir * 300f, Colors.Black, 0.15f);
                await W(0.08f);
            }
            await W(0.4f);
        }
        finally
        {
            foreach (var copy in copies) copy.Release();
        }
        // Back to normal: he's under the Architect, well below and in front of him, so his cast is seen
        EndIsolate();
        FadeOutAndFree(white, 0.2f);
        var below = new Vector2(target.X, ctx.ArchitectFeet.Y + Math.Max(110f, actor.Bounds.Size.Y * 0.45f));
        actor.StepForward(below, 0f);
        actor.SnapTo(below);
        actor.Visuals.Visible = true;
        await W(0.3f);
        actor.Anim("Cast");
        await W(0.45f);
        // Now he feels it
        while (hits.Left > 0)
        {
            Hit(ctx, hits, "vfx/vfx_bloody_impact", Blood);
            await W(0.1f);
        }
        await W(0.3f);
        ResetArchitect(ctx, 0.3f);
        actor.StepBack(0.3f);
        await W(0.3f);
    }

    /// <summary>A thick line drawn across, fading.</summary>
    private static void Streak(Vector2 from, Vector2 to, Color color, float time)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return;
        var line = new Line2D { Width = 18f, DefaultColor = color };
        line.AddPoint(from);
        line.AddPoint(to);
        container.AddChild(line);
        var tween = line.CreateTween();
        tween.TweenProperty(line, "width", 0f, time);
        tween.TweenCallback(Callable.From(line.QueueFree));
    }

    // ── Slal: paper spins, a jump, slow-mo spin; each bounce forces the Architect into a Form's shape ──
    private static List<Texture2D> SlalForms()
    {
        try
        {
            return SlalFormIcons().Select(icon => icon()).OfType<Texture2D>().ToList();
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Slal Forms: {e.Message}");
            return [];
        }
    }

    /// <summary>Each Form's big icon, loaded when called.</summary>
    internal static IEnumerable<Func<Texture2D?>> SlalFormIcons() =>
        ModelDb.CardPool<SlalTheEndlessCardPool>().AllCards
            .Where(SlalMechanicsHelper.IsFormPower)
            .Select(c => (Func<Texture2D?>)(() => SlalFormShiftSingleton.FindFormPower(c)?.BigIcon));

    private static async Task PaperSpin(FinaleActor actor, int turns, float time)
    {
        var scale = actor.Visuals.Scale;
        for (var i = 0; i < turns; i++)
        {
            var spin = actor.Visuals.CreateTween();
            spin.TweenProperty(actor.Visuals, "scale:x", 0f, time / 2f);
            spin.TweenProperty(actor.Visuals, "scale:x", -scale.X, time / 2f);
            spin.TweenProperty(actor.Visuals, "scale:x", 0f, time / 2f);
            spin.TweenProperty(actor.Visuals, "scale:x", scale.X, time / 2f);
            await W(time * 2f);
        }
    }

    private static async Task Slal(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        await PaperSpin(actor, 3, 0.09f);
        var top = new Vector2(ctx.ArchitectCenter.X, ctx.ArchitectBounds.Position.Y + ctx.ArchitectBounds.Size.Y * 0.15f);
        actor.JumpTo(top - new Vector2(ctx.ArchitectBounds.Size.X * 0.3f, 0f), 0.5f, 260f);
        await W(0.3f);
        // Time slows; he spins, casting
        actor.Anim("Cast");
        var slow = SlowMo(0.6f, 0.25f);
        await PaperSpin(actor, 1, 0.035f);
        await slow;
        await W(0.2f);
        var forms = SlalForms();
        var morph = new FormMorph(ctx);
        try
        {
            for (var i = 0; i < forms.Count; i++)
            {
                // Bounce on him...
                actor.MoveTo(top, 0.1f, Tween.TransitionType.Quad, Tween.EaseType.In);
                await W(0.1f);
                morph.Show(forms[i], ctx.Cosmetic);
                Hit(ctx, hits, null);
                // ...sent up and back at a slight random angle...
                var angle = (float)(ctx.Cosmetic.NextDouble() - 0.5) * 0.6f;
                var away = top + new Vector2(-170f, -230f).Rotated(angle);
                actor.MoveTo(away, 0.22f, Tween.TransitionType.Quad, Tween.EaseType.Out);
                await W(0.28f);
                // ...and a midair dash back
                if (i < forms.Count - 1) Speedlines(actor);
            }
            actor.MoveTo(top, 0.1f, Tween.TransitionType.Quad, Tween.EaseType.In);
            await W(0.1f);
        }
        finally
        {
            morph.End();
        }
        // His own shape again, and hurt; Slal is sent reeling by the shockwave
        Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
        Flash(ctx.ArchitectCenter, Colors.White, ctx.ArchitectBounds.Size.X * 2f, 0.35f);
        actor.Anim("Hit");
        var reel = actor.Visuals.CreateTween().SetParallel();
        reel.TweenProperty(actor.Visuals, "rotation", -Mathf.Tau, 0.45f);
        reel.TweenProperty(actor.Visuals, "global_position", actor.Home + new Vector2(-60f, 0f), 0.45f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        await W(0.6f);
        actor.Visuals.Rotation = 0f;
        actor.ReturnHome(0.3f);
        await W(0.3f);
    }

    /// <summary>
    /// The Architect forced into a Form's shape: his body hidden, the Form's icon stretched over his whole size and
    /// squashed around like a content-aware scale. <see cref="End"/> gives him his body back.
    /// </summary>
    private sealed class FormMorph(FinaleContext ctx)
    {
        private Sprite2D? _sprite;
        private CanvasItem? _body;

        public void Show(Texture2D icon, Random random)
        {
            if (ArchitectVisuals(ctx) is not { } visuals) return;
            if (_sprite == null)
            {
                _body = visuals.GetCurrentBody() as CanvasItem;
                if (_body != null) _body.Visible = false;
                _sprite = new Sprite2D();
                visuals.AddChild(_sprite);
            }
            var bounds = ctx.ArchitectBounds;
            _sprite.Texture = icon;
            _sprite.GlobalPosition = bounds.GetCenter();
            var parentScale = visuals.GlobalScale;
            var fit = new Vector2(bounds.Size.X / icon.GetWidth() / Math.Abs(parentScale.X), bounds.Size.Y / icon.GetHeight() / Math.Abs(parentScale.Y));
            // Squashed by the bounce, then warping back to his size (never quite the same way twice)
            var warp = new Vector2(1f + (float)(random.NextDouble() - 0.5) * 0.3f, 1f + (float)(random.NextDouble() - 0.5) * 0.3f);
            _sprite.Scale = new Vector2(fit.X * 1.4f, fit.Y * 0.5f);
            var tween = _sprite.CreateTween();
            tween.TweenProperty(_sprite, "scale", fit * warp, 0.18f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(_sprite, "scale", fit, 0.1f);
        }

        public void End()
        {
            if (_sprite != null && GodotObject.IsInstanceValid(_sprite)) _sprite.QueueFree();
            if (_body != null && GodotObject.IsInstanceValid(_body)) _body.Visible = true;
            _sprite = null;
            _body = null;
        }
    }

    // ── Fry: the Valkyrs one by one; the blade and the Dark Orbs fire; a slow-motion dash, and it all explodes ──
    private static async Task Fry(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        actor.Anim("Cast");
        await W(0.35f);
        var architectNode = ctx.ArchitectNode;
        var extras = new List<Node>();
        var orbs = new List<Node2D>();
        NSovereignBladeVfx? blade = null;
        var ownBlade = false;
        try
        {
            // White: slowed, a shadowy purple aura around him
            await Valkyr(ValkyrVisuals.Valkyr.White, ctx, actor);
            if (architectNode != null) CreatureLook.SetSpeed(architectNode, "strife_finale", 0.3f);
            if (Aura(ctx, new Color(0.38f, 0.1f, 0.55f), 0.75f, shake: false) is { } slowAura) extras.Add(slowAura);
            // Noire: a shadowy, frail aura and sweat
            await Valkyr(ValkyrVisuals.Valkyr.Noire, ctx, actor);
            if (Aura(ctx, new Color(0.12f, 0.02f, 0.2f), 0.9f, shake: true) is { } aura) extras.Add(aura);
            if (Sweat(ctx) is { } sweat) extras.Add(sweat);
            // Yellow and Red: carpet bombing
            await Valkyr(ValkyrVisuals.Valkyr.Yellow, ctx, actor);
            await Valkyr(ValkyrVisuals.Valkyr.Red, ctx, actor);
            var container = NCombatRoom.Instance?.CombatVfxContainer;
            for (var i = 0; i < 6; i++)
            {
                var x = ctx.ArchitectBounds.Position.X + ctx.ArchitectBounds.Size.X * (i / 5f);
                if (container != null) container.AddChildSafely(NFireBurstVfx.Create(new Vector2(x, ctx.ArchitectFeet.Y), 0.8f));
                if (i % 2 == 1) Hit(ctx, hits, "vfx/vfx_heavy_blunt");
                await W(0.1f);
            }
            // Blue: a Sovereign Blade, unless he has one
            await Valkyr(ValkyrVisuals.Valkyr.Blue, ctx, actor);
            (blade, ownBlade) = Blade(actor);
            await W(0.3f);
            // Violet: 5 Dark Orbs
            await Valkyr(ValkyrVisuals.Valkyr.Violet, ctx, actor);
            for (var i = 0; i < 5; i++)
            {
                var angle = Mathf.Pi + Mathf.Pi * i / 4f;
                var at = actor.Center + new Vector2(Mathf.Cos(angle) * 140f, Mathf.Sin(angle) * 110f);
                if (RealOrb(ModelDb.Orb<DarkOrb>(), at, 0.1f) is { } orb)
                {
                    orb.CreateTween().TweenProperty(orb, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                    orbs.Add(orb);
                }
                await W(0.08f);
            }
            // Green: stronger
            await Valkyr(ValkyrVisuals.Valkyr.Green, ctx, actor);
            foreach (var orb in orbs) orb.CreateTween().TweenProperty(orb, "scale", Vector2.One * 1.6f, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            if (blade != null && GodotObject.IsInstanceValid(blade)) blade.Forge(200f, showFlames: true);
            await W(0.4f);
            // The blade and the orbs fire
            if (blade != null && GodotObject.IsInstanceValid(blade)) blade.Attack(ctx.ArchitectCenter);
            foreach (var orb in orbs) Evoke(orb, ctx.ArchitectCenter);
            await W(0.15f);
            Hit(ctx, hits, "vfx/vfx_attack_slash", new Color(0.4f, 0.7f, 1f));
            await W(0.2f);
            // The dash, his attack, time slows for .5s
            actor.Anim("Attack");
            Speedlines(actor);
            actor.MoveTo(ctx.InFrontOfArchitect(actor, 0.05f), 0.1f, Tween.TransitionType.Expo, Tween.EaseType.In);
            await W(0.1f);
            await SlowMo(0.5f, 0.15f);
            // It all explodes
            foreach (var orb in orbs)
            {
                orb.CreateTween().TweenProperty(orb, "global_position", ctx.ArchitectCenter, 0.08f);
            }
            await W(0.08f);
            foreach (var orb in orbs)
            {
                Flash(orb.GlobalPosition, new Color(0.6f, 0.2f, 0.8f), 220f, 0.3f);
                orb.Visible = false;
            }
            if (ownBlade && blade != null && GodotObject.IsInstanceValid(blade))
            {
                Flash(ctx.ArchitectCenter, new Color(1f, 0.8f, 0.4f), 260f, 0.3f);
                blade.RemoveSovereignBlade();
                blade = null;
            }
            for (var i = 0; i < 3; i++)
            {
                Hit(ctx, hits, "vfx/vfx_starry_impact", new Color(0.6f, 0.2f, 0.8f), big: i == 2);
                await W(0.1f);
            }
        }
        finally
        {
            if (architectNode != null) CreatureLook.SetSpeed(architectNode, "strife_finale", null);
            foreach (var node in extras.Where(GodotObject.IsInstanceValid)) node.QueueFree();
            foreach (var orb in orbs.Where(GodotObject.IsInstanceValid)) orb.QueueFree();
            if (ownBlade && blade != null && GodotObject.IsInstanceValid(blade)) blade.RemoveSovereignBlade();
        }
        await W(0.3f);
        actor.ReturnHome(0.3f);
        await W(0.3f);
    }

    /// <summary>The Regent's Sovereign Blade over Fry: his own if he has one, otherwise one made for the occasion (true).</summary>
    private static (NSovereignBladeVfx? Blade, bool Made) Blade(FinaleActor actor)
    {
        if (!actor.Spawned && actor.Player?.Creature.GetCreatureNode() is { } node &&
            node.GetChildren().OfType<NSovereignBladeVfx>().FirstOrDefault() is { } existing)
        {
            return (existing, false);
        }
        if (actor.Anchor.Player is not { } owner) return (null, false);
        try
        {
            var card = ModelDb.Card<SovereignBlade>().ToMutable();
            card.Owner = owner;
            if (NSovereignBladeVfx.Create(card) is not { } blade) return (null, false);
            Node parent = !actor.Spawned && actor.Player?.Creature.GetCreatureNode() is { } own ? own : actor.Visuals;
            parent.AddChild(blade);
            blade.Position = Vector2.Zero;
            blade.Forge(0f, showFlames: true);
            return (blade, true);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Sovereign Blade: {e.Message}");
            return (null, false);
        }
    }

    /// <summary>A Valkyr pops up right behind Fry (a bit smaller, drawn behind him), flashes its color on the Architect, and goes.</summary>
    private static async Task Valkyr(ValkyrVisuals.Valkyr who, FinaleContext ctx, FinaleActor actor)
    {
        // Behind him: the layer behind the creatures (a spawned Fry is in it too, so below him there)
        var container = NCombatRoom.Instance?.BackCombatVfxContainer;
        var path = Path.Join(MainFile.ResPath, "images", "valkyrs", who.ToString().ToLowerInvariant() + ".png");
        if (container != null && ResourceLoader.Exists(path))
        {
            var sprite = new Sprite2D
            {
                Texture = GD.Load<Texture2D>(path),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = Vector2.One * 2.2f,
                Modulate = new Color(1f, 1f, 1f, 0f),
                ZIndex = actor.Visuals.ZIndex - 1,
            };
            container.AddChild(sprite);
            sprite.GlobalPosition = actor.Center + new Vector2(-actor.Bounds.Size.X * 0.4f, -actor.Bounds.Size.Y * 0.15f);
            var tween = sprite.CreateTween();
            tween.TweenProperty(sprite, "modulate:a", 1f, 0.1f);
            tween.TweenInterval(0.25f);
            tween.TweenProperty(sprite, "modulate:a", 0f, 0.15f);
            tween.TweenCallback(Callable.From(sprite.QueueFree));
        }
        Shoot(actor.Center, ctx.ArchitectCenter, ValkyrVisuals.ColorOf(who), 60f, 0.2f);
        await W(0.32f);
    }

    /// <summary>
    /// A shadowy, flickering aura behind the Architect (normal blending, so dark colors show). White's is purple; Noire's
    /// is darker and makes him tremble (frail).
    /// </summary>
    private static Node2D? Aura(FinaleContext ctx, Color color, float alpha, bool shake)
    {
        if (NCombatRoom.Instance?.BackCombatVfxContainer is not { } container) return null;
        var size = Math.Max(ctx.ArchitectBounds.Size.X, ctx.ArchitectBounds.Size.Y) * 1.5f;
        var aura = new Sprite2D
        {
            Texture = FinaleFx.Glow,
            Modulate = new Color(color, 0f),
            Scale = Vector2.One * (size / 128f),
        };
        container.AddChild(aura);
        aura.GlobalPosition = ctx.ArchitectCenter;
        aura.CreateTween().TweenProperty(aura, "modulate:a", alpha, 0.25f);
        var flicker = aura.CreateTween().SetLoops();
        flicker.TweenProperty(aura, "scale", aura.Scale * 1.12f, 0.35f).SetTrans(Tween.TransitionType.Sine);
        flicker.TweenProperty(aura, "scale", aura.Scale * 0.95f, 0.35f).SetTrans(Tween.TransitionType.Sine);
        if (shake && ArchitectVisuals(ctx) is { } visuals)
        {
            var x = visuals.Position.X;
            var tremble = visuals.CreateTween().SetLoops(12);
            tremble.TweenProperty(visuals, "position:x", x + 4f, 0.05f);
            tremble.TweenProperty(visuals, "position:x", x - 4f, 0.05f);
            tremble.Finished += () => { if (GodotObject.IsInstanceValid(visuals)) visuals.Position = new Vector2(x, visuals.Position.Y); };
        }
        return aura;
    }

    /// <summary>Come What May's sweat drops on the Architect's head.</summary>
    private static Node2D? Sweat(FinaleContext ctx)
    {
        if (ArchitectVisuals(ctx) is not { } visuals) return null;
        var path = Path.Join(MainFile.ResPath, "scenes", "fx", "tears.tscn");
        if (!ResourceLoader.Exists(path)) return null;
        var tears = GD.Load<PackedScene>(path).Instantiate<Node2D>();
        visuals.AddChild(tears);
        tears.GlobalPosition = visuals.GlobalPosition;
        var bounds = ctx.ArchitectBounds;
        var head = ShionVfx.HeadTop(bounds, false) - visuals.GlobalPosition;
        var y = bounds.Position.Y + bounds.Size.Y * 0.18f - visuals.GlobalPosition.Y;
        var gap = bounds.Size.X * 0.14f;
        tears.Call("set_head", new Vector2(head.X - gap, y), new Vector2(head.X + gap, y));
        tears.Call("set_stacks", 3);
        tears.Call("set_active", true);
        return tears;
    }

    // ── Fool: one arrow, then two, then three (the game's own, the ones it leaves stuck in enemies), all over the
    // Architect's body, each volley making him reel back; then a giant golden one that carries him off and pins him to the
    // wall, up in the air, for a moment ──

    /// <summary>
    /// Where the arrows of each volley hit: on his body, not just in his bounds (mostly spear and empty air): this far from
    /// one of his bones to another. They stay there as he moves.
    /// </summary>
    private static readonly (string From, string To, float At)[][] FoolVolleys =
    [
        [("body_upper", "neck", 0.3f)],
        [("cog4", "foot_f1", 0.5f), ("arm_upper_f", "arm_lower_f", 0.6f)],
        [("face", "face", 0f), ("foot2_b", "foot2_b", 0f), ("sleeve_f2", "sleeve_f2", 0f)],
    ];

    /// <summary>How long he stays pinned to the wall.</summary>
    private const float FoolPinTime = 1.5f;

    // The base game's arrow, in two halves: the tail sticks out in front of the body, the head comes out behind it (beta only,
    // like the Fool). Same picture size; this is the point where it goes in, and how much the drawing slopes down.
    internal const string FoolArrowFront = "res://images/vfx/arrow_fg.png";
    internal const string FoolArrowBack = "res://images/vfx/arrow_bg.png";
    private static readonly Vector2 FoolArrowEntry = new(237f, 83f);
    private static readonly Vector2 FoolArrowSize = new(501f, 182f);
    private const float FoolArrowSlope = 0.19f;
    private const float FoolArrowScale = 0.5f;
    private const float FoolGiantScale = 3f;
    private const float FoolArrowFlight = 0.12f;
    private const string FoolShotSfx = "event:/sfx/characters/fool/fool_shot";

    private static async Task Fool(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var arrows = new List<Node2D>();
        var architect = ArchitectVisuals(ctx);
        var start = architect?.GlobalPosition ?? ctx.ArchitectFeet;
        var view = ctx.Viewport;
        var size = ctx.ArchitectBounds.Size;
        Vector2 Heart() => BodyPoint(ctx, "body_upper", "neck", 0f);
        // From his feet to his heart, upright: what he turns around
        var offset = Heart() - start;
        // Reeling or pinned, his heart stays this far inside the screen
        var wallX = Math.Max(start.X + offset.X, view.End.X - size.X * 0.3f);
        try
        {
            // One, two, three: further back each time
            for (var v = 0; v < FoolVolleys.Length; v++)
            {
                var volley = FoolVolleys[v];
                actor.Anim("Attack");
                var back = new Vector2(Math.Min(start.X + offset.X + size.X * 0.09f * (v + 1) * (v + 2) / 2f, wallX), start.Y + offset.Y);
                await Task.WhenAll(volley.Select((target, i) => FoolShot(ctx, actor, hits, target, i * 0.05f, arrows)));
                Knock(architect, offset, back, 0.1f + 0.06f * v, 0.16f);
                await W(0.2f);
                // He finds his balance again before the next ones
                Knock(architect, offset, back, 0f, 0.2f);
                await W(0.25f);
            }

            // The giant one: it grows on his bow, gathering light...
            var gold = new Color(1f, 0.85f, 0.3f);
            var bow = actor.Center + new Vector2(actor.Bounds.Size.X * 0.4f, 0f);
            var angle = (Heart() - bow).Angle() - FoolArrowSlope;
            var unit = ArchitectScale(ctx);
            var giant = WholeArrow(bow, angle, FoolArrowScale * unit * 0.6f, arrows, GoldenArrow);
            var light = Orb(bow, new Color(1f, 0.9f, 0.5f, 0.7f), 60f);
            if (light != null)
            {
                arrows.Add(light);
                light.CreateTween().TweenProperty(light, "scale", light.Scale * 9f, 0.7f);
            }
            giant?.CreateTween().TweenProperty(giant, "scale", Vector2.One * (FoolGiantScale * unit), 0.7f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            for (var i = 0; i < 4; i++)
            {
                SpeedBurst(bow, gold);
                NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
                await W(0.2f);
            }
            // ...goes right through him...
            actor.Anim("Attack");
            SfxCmd.Play(FoolShotSfx);
            FadeOutAndFree(light, 0.15f);
            giant?.CreateTween().TweenProperty(giant, "global_position", Heart(), FoolArrowFlight);
            await W(FoolArrowFlight);
            giant?.QueueFree();
            if (giant != null) arrows.Remove(giant);
            var turned = angle;
            StickArrow(ctx, Heart, angle, FoolGiantScale, arrows, GoldenArrow, () => turned);
            Flash(Heart(), gold, 500f, 0.3f);
            Hit(ctx, hits, "vfx/vfx_starry_impact", gold, big: true);
            // ...and takes him with it, up to the wall (the edge of the screen)
            var pin = new Vector2(wallX, Math.Max(view.Position.Y + size.Y * 0.75f, start.Y + offset.Y - view.Size.Y * 0.35f));
            const float carry = 0.22f;
            const float pinAngle = -0.35f;
            Knock(architect, offset, pin, 0.35f, carry);
            architect?.CreateTween().TweenMethod(Callable.From<float>(a => turned = a), angle, pinAngle - FoolArrowSlope, carry);
            await W(carry);
            NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
            Cracks(ctx, pin, size.Y * 0.55f, arrows);
            Splash(pin, new Color(0.6f, 0.6f, 0.65f), 2f, 60);
            Flash(pin, Colors.White, 420f, 0.2f);
            Hurt(ctx);
            // Hanging there: he swings around the arrow, less and less
            if (architect != null)
            {
                architect.CreateTween().TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(architect)) return;
                    var swing = 0.35f * Mathf.Cos(t * 7f) * Mathf.Exp(-t * 2f);
                    architect.Rotation = swing;
                    architect.GlobalPosition = pin - offset.Rotated(swing);
                }), 0f, FoolPinTime, FoolPinTime);
            }
            await W(FoolPinTime);
            // The arrows fade: he drops off the wall, lands, and slides back to his spot in a cloud of dust
            foreach (var arrow in arrows.Where(GodotObject.IsInstanceValid)) FadeOutAndFree(arrow, 0.2f);
            arrows.Clear();
            var landing = new Vector2(Mathf.Lerp(pin.X, start.X, 0.25f), start.Y);
            if (architect != null)
            {
                var fall = architect.CreateTween().SetParallel();
                fall.TweenProperty(architect, "global_position", landing, 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                fall.TweenProperty(architect, "rotation", 0f, 0.35f);
            }
            await W(0.35f);
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
            Splash(landing, SlideDust, 1.3f, 40);
            const float slide = 0.9f;
            Slide(architect, start, slide);
            await W(slide);
            StandUp(architect, start);
            await W(0.25f);
        }
        finally
        {
            foreach (var arrow in arrows.Where(GodotObject.IsInstanceValid)) FadeOutAndFree(arrow, 0.3f);
            if (architect != null && GodotObject.IsInstanceValid(architect))
            {
                architect.Rotation = 0f;
                architect.GlobalPosition = start;
                SpineShadow(architect, true);
            }
        }
    }

    /// <summary>One arrow of a volley, from his bow into the Architect.</summary>
    private static async Task FoolShot(FinaleContext ctx, FinaleActor actor, FinaleHits hits, (string From, string To, float At) target,
        float delay, List<Node2D> arrows)
    {
        if (delay > 0f) await W(delay);
        Vector2 Target() => BodyPoint(ctx, target.From, target.To, target.At);
        SfxCmd.Play(FoolShotSfx);
        var from = actor.Center;
        var angle = (Target() - from).Angle() - FoolArrowSlope + (float)(ctx.Cosmetic.NextDouble() - 0.5) * 0.3f;
        var arrow = WholeArrow(from, angle, FoolArrowScale * ArchitectScale(ctx), arrows, null);
        arrow?.CreateTween().TweenProperty(arrow, "global_position", Target(), FoolArrowFlight);
        await W(FoolArrowFlight);
        if (arrow != null)
        {
            arrows.Remove(arrow);
            if (GodotObject.IsInstanceValid(arrow)) arrow.QueueFree();
        }
        StickArrow(ctx, Target, angle, FoolArrowScale, arrows, null);
        Flash(Target(), Colors.White, 130f, 0.12f);
        Hit(ctx, hits, "vfx/vfx_attack_slash");
    }

    /// <summary>The cracked wall behind him: jagged lines all around <paramref name="at"/>.</summary>
    private static void Cracks(FinaleContext ctx, Vector2 at, float radius, List<Node2D> nodes)
    {
        if (ctx.BackLayer is not { } layer) return;
        var cracks = new Node2D();
        layer.AddChild(cracks);
        cracks.GlobalPosition = at;
        nodes.Add(cracks);
        const int count = 11;
        for (var i = 0; i < count; i++)
        {
            var direction = Vector2.Right.Rotated(Mathf.Tau * (i + (float)ctx.Cosmetic.NextDouble() * 0.6f) / count);
            var length = radius * (0.55f + (float)ctx.Cosmetic.NextDouble() * 0.45f);
            var thin = new Curve();
            thin.AddPoint(new Vector2(0f, 1f));
            thin.AddPoint(new Vector2(1f, 0.1f));
            var line = new Line2D { Width = 9f, WidthCurve = thin, DefaultColor = new Color(0.04f, 0.03f, 0.06f, 0.85f) };
            const int segments = 5;
            for (var k = 0; k <= segments; k++)
            {
                var sway = k == 0 ? 0f : (float)(ctx.Cosmetic.NextDouble() - 0.5) * length * 0.2f;
                line.AddPoint(direction * (length * k / segments) + direction.Orthogonal() * sway);
            }
            cracks.AddChild(line);
        }
    }

    /// <summary>A point of the Architect's body: between two of his bones, where they are right now.</summary>
    private static Vector2 BodyPoint(FinaleContext ctx, string from, string to, float at)
    {
        var architect = ArchitectVisuals(ctx);
        return BonePoint(architect, from) is { } a && BonePoint(architect, to) is { } b ? a.Lerp(b, at) : ctx.ArchitectCenter;
    }

    /// <summary>One half of the arrow, its entry point on the node's origin. Null without the base game's pictures.</summary>
    private static Sprite2D? ArrowHalf(string path, Material? look) => !ResourceLoader.Exists(path) ? null : new Sprite2D
    {
        Texture = GD.Load<Texture2D>(path),
        Offset = FoolArrowSize * 0.5f - FoolArrowEntry,
        Material = look,
    };

    /// <summary>A whole arrow, in front of everyone, its entry point at <paramref name="at"/>.</summary>
    private static Node2D? WholeArrow(Vector2 at, float angle, float scale, List<Node2D> arrows, Material? look)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var arrow = new Node2D { Rotation = angle, Scale = Vector2.One * scale };
        foreach (var path in new[] { FoolArrowBack, FoolArrowFront })
        {
            if (ArrowHalf(path, look) is { } half) arrow.AddChild(half);
        }
        arrows.Add(arrow);
        container.AddChild(arrow);
        arrow.GlobalPosition = at;
        return arrow;
    }

    /// <summary>The arrow stuck through his body at <paramref name="target"/>, following it: its tail in front, its head behind.</summary>
    private static void StickArrow(FinaleContext ctx, Func<Vector2> target, float angle, float scale,
        List<Node2D> arrows, Material? look, Func<float>? turn = null)
    {
        if (ArchitectVisuals(ctx)?.GetCurrentBody() is not { } body || !GodotObject.IsInstanceValid(body)) return;
        foreach (var (path, behind) in new[] { (FoolArrowBack, true), (FoolArrowFront, false) })
        {
            if (ArrowHalf(path, look) is not { } half) continue;
            half.ShowBehindParent = behind;
            body.AddChild(half);
            half.GlobalRotation = angle;
            half.GlobalScale = Vector2.One * (scale * ArchitectScale(ctx));
            half.GlobalPosition = target();
            half.CreateTween().SetLoops().TweenMethod(Callable.From<float>(_ =>
            {
                if (!GodotObject.IsInstanceValid(half)) return;
                half.GlobalPosition = target();
                // Otherwise it turns with him
                if (turn != null) half.GlobalRotation = turn();
            }), 0f, 1f, 1f);
            arrows.Add(half);
        }
    }

    private static float ArchitectScale(FinaleContext ctx) =>
        ArchitectVisuals(ctx) is { } visuals ? Math.Abs(visuals.GetGlobalTransform().Scale.X) : 1f;

    private static ShaderMaterial? _goldenArrow;

    /// <summary>The same arrow, all in gold (its feathers and its glow are red and green).</summary>
    private static ShaderMaterial GoldenArrow => _goldenArrow ??= new ShaderMaterial
    {
        Shader = new Shader
        {
            Code = """
                   shader_type canvas_item;
                   void fragment() {
                       vec4 c = texture(TEXTURE, UV);
                       float light = max(c.r, max(c.g, c.b));
                       COLOR = vec4(mix(vec3(0.55, 0.32, 0.05), vec3(1.0, 0.88, 0.4), light) * 1.1, c.a);
                   }
                   """,
        },
    };

    // ── Gunvolt & Copen: their mod plays it (Final X-Shredder); without it, the generic one ──
    private static async Task Gunvolt(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        bool played;
        try
        {
            Task Hit1()
            {
                if (hits.Left > 0) Hit(ctx, hits, "vfx/vfx_attack_slash", new Color(0.4f, 0.8f, 1f));
                return Task.CompletedTask;
            }
            // Not in the party: the Gunvolt mod plays it on the visuals spawned for the finale
            played = actor.Spawned
                ? await GunvoltFinaleInterop.FinalXShredderSpawned(actor.Visuals, ctx.ArchitectCreature, Hit1)
                : await GunvoltFinaleInterop.FinalXShredder(actor.Anchor, ctx.ArchitectCreature, Hit1);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: Final X-Shredder failed: {e.Message}");
            played = false;
        }
        if (!played) await Generic(ctx, actor, hits);
    }

    // ── Euden: his mod plays it (Exalted Glory, with his allies); without it, the generic one ──
    private const int EudenHits = 8;

    private static async Task Euden(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        bool played;
        try
        {
            var count = 0;
            Task Hit1()
            {
                count++;
                if (hits.Left > 0) Hit(ctx, hits, "vfx/vfx_attack_slash", new Color(1f, 0.85f, 0.4f), big: count == EudenHits);
                return Task.CompletedTask;
            }
            played = await EudenFinaleInterop.ExaltedGlory(actor.Visuals, ctx.ArchitectCreature, Hit1);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: Exalted Glory failed: {e.Message}");
            played = false;
        }
        if (!played) await Generic(ctx, actor, hits);
    }

    // ── Any other character: speed lines and their usual Architect attack ──
    private static async Task Generic(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        List<string> vfx;
        try { vfx = actor.Character.GetArchitectAttackVfx(); }
        catch (Exception) { vfx = []; }
        if (vfx.Count == 0) vfx = ["vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt"];
        Speedlines(actor);
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.2f);
        await W(0.2f);
        var count = 5;
        for (var i = 0; i < count && hits.Left > 0; i++)
        {
            actor.Anim("Attack");
            Hit(ctx, hits, vfx[i % vfx.Count], big: i == count - 1);
            await W(0.2f);
        }
        await W(0.2f);
        actor.ReturnHome(0.3f);
        await W(0.3f);
    }

    // ── The ancients' cards: a volley of explosions ──
    public static async Task AncientVolley(FinaleContext ctx, Player owner, FinaleHits hits)
    {
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        var colors = new[] { new Color(0.5f, 0.9f, 1f), new Color(0.6f, 0.4f, 1f), new Color(1f, 0.55f, 0.2f) };
        for (var i = 0; i < AncientVolleyHits; i++)
        {
            var at = ctx.ArchitectCenter + new Vector2(
                (float)(ctx.Cosmetic.NextDouble() - 0.5) * ctx.ArchitectBounds.Size.X,
                (float)(ctx.Cosmetic.NextDouble() - 0.5) * ctx.ArchitectBounds.Size.Y);
            if (container != null)
            {
                container.AddChildSafely(NFireBurstVfx.Create(new Vector2(at.X, ctx.ArchitectFeet.Y), 0.9f, colors[i % colors.Length]));
            }
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", colors[i % colors.Length], big: i == AncientVolleyHits - 1, at: at);
            await W(0.14f);
        }
        await W(0.3f);
    }
}
