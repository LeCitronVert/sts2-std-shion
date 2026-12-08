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

    private enum Kind { Ironclad, Silent, Defect, Regent, Necrobinder, Shion, Seels, Slal, Fry, Fool, Gunvolt, Generic }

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
        _ => Kind.Generic,
    };

    public static int HitCount(FinaleActor actor) => KindOf(actor) switch
    {
        Kind.Ironclad => 9,
        Kind.Silent => 10,
        Kind.Defect => 12,
        Kind.Regent => 6,
        Kind.Necrobinder => 6,
        Kind.Shion => 16,
        Kind.Seels => 7,
        Kind.Slal => SlalForms().Count + 1,
        Kind.Fry => 10,
        Kind.Fool => 11,
        Kind.Gunvolt => 12,
        _ => 5,
    };

    public static Task Play(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits) => KindOf(actor) switch
    {
        Kind.Ironclad => Ironclad(ctx, actor, hits),
        Kind.Silent => Silent(ctx, actor, actors, hits),
        Kind.Defect => Defect(ctx, actor, hits),
        Kind.Regent => Regent(ctx, actor, hits),
        Kind.Necrobinder => Necrobinder(ctx, actor, hits),
        Kind.Shion => Shion(ctx, actor, hits),
        Kind.Seels => Seels(ctx, actor, actors, hits),
        Kind.Slal => Slal(ctx, actor, hits),
        Kind.Fry => Fry(ctx, actor, hits),
        Kind.Fool => Fool(ctx, actor, hits),
        Kind.Gunvolt => Gunvolt(ctx, actor, hits),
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

    // ── Defect: every orb type circles him; they surround the Architect for 0.5s, converge, and 12 explosions ──
    private static IEnumerable<OrbModel> AllOrbs()
    {
        var orbs = ModelDb.Orbs.ToList();
        try { orbs.Add(ModelDb.Orb<GlassOrb>()); }
        catch (Exception) { /* not in this version */ }
        return orbs;
    }

    private static readonly string[] OrbVfx =
        ["vfx/vfx_attack_lightning", "vfx/vfx_attack_blunt", "vfx/vfx_starry_impact", "vfx/vfx_heavy_blunt"];

    private static async Task Defect(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var orbs = AllOrbs().Select(o => RealOrb(o, actor.Center)).OfType<Node2D>().ToList();
        try
        {
            // Gently spinning around him
            await Circle(orbs, () => actor.Center, actor.Bounds.Size.X * 0.9f, 1.2f, 0.6f, travel: 0.3f);
            actor.Anim("Cast");
            await W(0.25f);
            // Around the Architect, staying put for 0.5s
            var radius = Math.Max(ctx.ArchitectBounds.Size.X, ctx.ArchitectBounds.Size.Y) * 0.6f;
            await Circle(orbs, () => ctx.ArchitectCenter, radius, 0.5f, 0f, travel: 0.3f);
            // Converging in a single point
            foreach (var orb in orbs)
            {
                orb.CreateTween().TweenProperty(orb, "global_position", ctx.ArchitectCenter, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
            }
            await W(0.2f);
            Flash(ctx.ArchitectCenter, Colors.White, 300f, 0.3f);
            // 12 explosions: lightning, frost, dark, plasma, glass in turn
            for (var i = 0; i < 12; i++)
            {
                var orb = orbs.Count > 0 ? orbs[i % orbs.Count] : null;
                var at = ctx.ArchitectCenter + new Vector2((float)(ctx.Cosmetic.NextDouble() - 0.5) * 120f, (float)(ctx.Cosmetic.NextDouble() - 0.5) * 160f);
                Evoke(orb, at);
                Hit(ctx, hits, OrbVfx[i % OrbVfx.Length], big: i == 11);
                await W(0.12f);
            }
        }
        finally
        {
            foreach (var orb in orbs) FadeOutAndFree(orb, 0.2f);
        }
        await W(0.4f);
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

    // ── Necrobinder: Osty grows 5× while she strains; she casts; he smashes the Architect again and again ──
    private static async Task Necrobinder(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var (osty, spawned) = OstyVisuals(actor);
        if (osty == null)
        {
            await Generic(ctx, actor, hits);
            return;
        }
        var home = osty.GlobalPosition;
        var scale = osty.Scale;
        if (spawned)
        {
            osty.GlobalPosition = actor.Home + new Vector2(actor.Bounds.Size.X * 0.7f, 0f);
            home = osty.GlobalPosition;
            osty.Modulate = new Color(1f, 1f, 1f, 0f);
            osty.CreateTween().TweenProperty(osty, "modulate:a", 1f, 0.2f);
        }
        actor.Anim("Cast");
        await W(0.45f);
        // Her cast animation, over and over, as he grows
        var grow = osty.CreateTween();
        grow.TweenProperty(osty, "scale", scale * 5f, 1.6f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        for (var i = 0; i < 5; i++)
        {
            actor.Anim("Cast");
            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
            await W(0.32f);
        }
        // Both stop; she casts again
        await W(0.3f);
        actor.Anim("Cast");
        await W(0.35f);
        var big = scale * 5f;
        var above = new Vector2(ctx.ArchitectCenter.X, ctx.ArchitectBounds.Position.Y - 40f);
        osty.CreateTween().TweenProperty(osty, "global_position", above, 0.45f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await W(0.5f);
        var architect = ArchitectVisuals(ctx);
        var architectScale = architect?.Scale ?? Vector2.One;
        for (var i = 0; i < 6; i++)
        {
            SpineAnim(osty, "attack");
            var slam = osty.CreateTween();
            // All the way down to the ground: the Architect is flattened under him, so Osty is in full view
            slam.TweenProperty(osty, "global_position", new Vector2(above.X, ctx.ArchitectFeet.Y), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            slam.TweenInterval(0.1f);
            slam.TweenProperty(osty, "global_position", above, 0.16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            await W(0.1f);
            // Squashed flat into the ground, then stretched back past his size
            if (architect != null)
            {
                var squash = architect.CreateTween();
                squash.TweenProperty(architect, "scale", new Vector2(architectScale.X * 1.6f, architectScale.Y * 0.08f), 0.04f);
                squash.TweenInterval(0.08f);
                squash.TweenProperty(architect, "scale", new Vector2(architectScale.X * 0.85f, architectScale.Y * 1.2f), 0.1f);
                squash.TweenProperty(architect, "scale", architectScale, 0.08f);
            }
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: i == 5);
            await W(0.24f);
        }
        if (architect != null) architect.Scale = architectScale;
        var back = osty.CreateTween().SetParallel();
        back.TweenProperty(osty, "global_position", home, 0.45f);
        back.TweenProperty(osty, "scale", scale, 0.45f);
        await W(0.5f);
        if (spawned)
        {
            FadeOutAndFree(osty, 0.2f);
            await W(0.2f);
        }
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
            return ModelDb.CardPool<SlalTheEndlessCardPool>().AllCards
                .Where(SlalMechanicsHelper.IsFormPower)
                .Select(c => SlalFormShiftSingleton.FindFormPower(c)?.BigIcon)
                .OfType<Texture2D>()
                .ToList();
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Slal Forms: {e.Message}");
            return [];
        }
    }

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

    // ── Fool: 10 arrows stuck in him; the last one grows 10×, golden and bathed in light ──
    private static async Task Fool(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var arrows = new List<Node2D>();
        try
        {
            for (var i = 0; i < 10; i++)
            {
                actor.Anim("Attack");
                var at = ctx.ArchitectCenter + new Vector2(
                    (float)(ctx.Cosmetic.NextDouble() - 0.5) * ctx.ArchitectBounds.Size.X * 0.6f,
                    (float)(ctx.Cosmetic.NextDouble() - 0.5) * ctx.ArchitectBounds.Size.Y * 0.6f);
                if (Arrow(actor.Center, at, new Color(0.85f, 0.75f, 0.6f), 1f) is { } arrow) arrows.Add(arrow);
                await W(0.12f);
                Hit(ctx, hits, "vfx/vfx_attack_slash");
            }
            await W(0.3f);
            actor.Anim("Attack");
            var gold = new Color(1f, 0.85f, 0.3f);
            var light = Orb(ctx.ArchitectCenter, new Color(1f, 0.9f, 0.5f, 0.7f), 60f);
            if (light != null)
            {
                arrows.Add(light);
                light.CreateTween().TweenProperty(light, "scale", light.Scale * 12f, 0.8f);
            }
            if (Arrow(actor.Center, ctx.ArchitectCenter, gold, 1f) is { } last)
            {
                arrows.Add(last);
                last.CreateTween().TweenProperty(last, "scale", Vector2.One * 10f, 0.8f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }
            await W(0.8f);
            Hit(ctx, hits, "vfx/vfx_starry_impact", gold, big: true);
            await W(0.5f);
        }
        finally
        {
            foreach (var arrow in arrows) FadeOutAndFree(arrow, 0.3f);
        }
    }

    /// <summary>An arrow shot from <paramref name="from"/> that sticks at <paramref name="to"/>.</summary>
    private static Node2D? Arrow(Vector2 from, Vector2 to, Color color, float size)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var arrow = new Node2D();
        var shaft = new Line2D { Width = 4f, DefaultColor = color };
        shaft.AddPoint(new Vector2(-40f, 0f));
        shaft.AddPoint(new Vector2(0f, 0f));
        var head = new Polygon2D { Color = color, Polygon = [new(0f, -7f), new(14f, 0f), new(0f, 7f)] };
        arrow.AddChild(shaft);
        arrow.AddChild(head);
        container.AddChild(arrow);
        arrow.GlobalPosition = from;
        arrow.Rotation = (to - from).Angle();
        arrow.Scale = Vector2.One * size;
        arrow.CreateTween().TweenProperty(arrow, "global_position", to, 0.12f);
        return arrow;
    }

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
