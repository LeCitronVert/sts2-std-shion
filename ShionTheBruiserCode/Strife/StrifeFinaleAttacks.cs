using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Monsters;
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
/// Every character's super attack in the Architect finale (<see cref="StrifeFinale"/>), rough versions of the spec's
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
        Kind.Fry => 7,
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

    // ── Ironclad: 8 quick blows, a jump and a heavy blow, slow motion, purple blood ──
    private static async Task Ironclad(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.25f);
        await W(0.25f);
        for (var i = 0; i < 8; i++)
        {
            actor.Anim("Attack");
            await W(0.08f);
            Hit(ctx, hits, i % 2 == 0 ? "vfx/vfx_attack_blunt" : "vfx/vfx_attack_slash");
            await W(0.07f);
        }
        actor.JumpTo(ctx.InFrontOfArchitect(actor, 0.05f), 0.45f, 260f);
        await W(0.35f);
        actor.Anim("Attack");
        var slow = SlowMo(0.75f, 0.15f);
        await W(0.05f);
        await slow;
        actor.MoveTo(ctx.InFrontOfArchitect(actor, -0.1f), 0.08f);
        await W(0.08f);
        Hit(ctx, hits, "vfx/vfx_bloody_impact", Purple, big: true);
        await W(0.4f);
        actor.ReturnHome(0.35f);
        await W(0.35f);
    }

    // ── Silent: a green haze, only silhouettes; she appears behind him for 10 quick hits ──
    private static async Task Silent(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        var haze = Screen(new Color(0.25f, 0.6f, 0.3f, 0.55f), behindCreatures: false, fadeIn: 0.3f);
        Silhouettes(true, actors);
        actor.Anim("Cast");
        await W(0.45f);
        actor.Fade(0f, 0.1f);
        await W(0.12f);
        actor.SnapTo(ctx.BehindArchitect(actor));
        actor.Face(false);
        actor.Fade(1f, 0.1f);
        await W(0.12f);
        for (var i = 0; i < 10; i++)
        {
            actor.Anim("Attack");
            Hit(ctx, hits, "vfx/vfx_attack_slash", i % 2 == 0 ? Green : Purple);
            await W(0.09f);
        }
        await W(0.3f);
        Silhouettes(false, actors);
        FadeOutAndFree(haze, 0.3f);
        actor.Fade(0f, 0.1f);
        await W(0.12f);
        actor.ReturnHome(0f);
        actor.Fade(1f, 0.2f);
        await W(0.2f);
    }

    // ── Defect: every orb type circles him, then surrounds the Architect, converges and 12 explosions ──
    private static readonly Color[] OrbColors =
    [
        new(1f, 0.95f, 0.4f), // Lightning
        new(0.55f, 0.85f, 1f), // Frost
        new(0.6f, 0.2f, 0.8f), // Dark
        new(1f, 0.5f, 0.85f), // Plasma
        new(1f, 0.45f, 0.15f), // Glass/other
    ];

    private static readonly string[] OrbVfx =
        ["vfx/vfx_attack_lightning", "vfx/vfx_attack_blunt", "vfx/vfx_starry_impact", "vfx/vfx_heavy_blunt"];

    private static async Task Defect(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var orbs = new List<Sprite2D>();
        for (var i = 0; i < OrbColors.Length; i++)
        {
            if (Orb(actor.Center, OrbColors[i], 90f) is { } orb) orbs.Add(orb);
        }
        // Circling him
        await Circle(orbs, () => actor.Center, 140f, 0.9f, 1.5f);
        actor.Anim("Cast");
        await W(0.2f);
        // Around the Architect for 0.5s
        await Circle(orbs, () => ctx.ArchitectCenter, ctx.ArchitectBounds.Size.X * 0.6f, 0.5f, 0.5f, travel: 0.25f);
        foreach (var orb in orbs)
        {
            orb.CreateTween().TweenProperty(orb, "global_position", ctx.ArchitectCenter, 0.2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
        await W(0.2f);
        foreach (var orb in orbs) orb.QueueFree();
        for (var i = 0; i < 12; i++)
        {
            Hit(ctx, hits, OrbVfx[i % OrbVfx.Length], OrbColors[i % OrbColors.Length], big: i == 11);
            await W(0.1f);
        }
        await W(0.3f);
    }

    /// <summary>Sprites circling a point (that may move) for a while; with <paramref name="travel"/>, they get there first.</summary>
    private static async Task Circle(List<Sprite2D> sprites, Func<Vector2> center, float radius, float time, float turns, float travel = 0f)
    {
        const float step = 0.03f;
        var elapsed = 0f;
        var starts = sprites.Select(s => GodotObject.IsInstanceValid(s) ? s.GlobalPosition : Vector2.Zero).ToList();
        while (elapsed < time + travel)
        {
            var c = center();
            for (var i = 0; i < sprites.Count; i++)
            {
                if (!GodotObject.IsInstanceValid(sprites[i])) continue;
                var angle = Mathf.Tau * (i / (float)sprites.Count + turns * elapsed / Math.Max(0.01f, time + travel));
                var target = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * radius;
                var t = travel > 0 ? Math.Min(1f, elapsed / travel) : 1f;
                sprites[i].GlobalPosition = starts[i].Lerp(target, t);
            }
            await W(step);
            elapsed += step;
        }
    }

    // ── Regent: flies to the middle, a volley of minions, then a hyperbeam ──
    private static async Task Regent(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var middle = new Vector2((actor.Home.X + ctx.ArchitectBounds.Position.X) / 2f, actor.Home.Y - 120f);
        actor.MoveTo(middle, 0.5f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
        await W(0.5f);
        actor.Anim("Cast");
        await W(0.25f);
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        for (var i = 0; i < 4; i++)
        {
            if (container != null) container.AddChildSafely(NMinionDiveBombVfx.Create(actor.Center, ctx.ArchitectFeet));
            await W(0.18f);
        }
        await W(0.35f);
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
        actor.ReturnHome(0.4f);
        await W(0.4f);
    }

    // ── Necrobinder: Osty grows 5×, flies above the Architect and smashes him again and again ──
    private static async Task Necrobinder(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var (osty, spawned) = OstyVisuals(actor);
        actor.Anim("Cast");
        await W(0.35f);
        if (osty == null)
        {
            await Generic(ctx, actor, hits);
            return;
        }
        var home = osty.GlobalPosition;
        var scale = osty.Scale;
        if (spawned)
        {
            osty.GlobalPosition = actor.Home + new Vector2(actor.Bounds.Size.X * 0.6f, 0f);
            home = osty.GlobalPosition;
        }
        var grow = osty.CreateTween();
        grow.TweenProperty(osty, "scale", scale * 5f, 1.2f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        for (var i = 0; i < 4; i++)
        {
            actor.Anim("Hit");
            await W(0.3f);
        }
        actor.Anim("Cast");
        await W(0.3f);
        var above = new Vector2(ctx.ArchitectCenter.X, ctx.ArchitectBounds.Position.Y - 80f);
        osty.CreateTween().TweenProperty(osty, "global_position", above, 0.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await W(0.45f);
        var big = scale * 5f;
        for (var i = 0; i < 6; i++)
        {
            var slam = osty.CreateTween();
            slam.TweenProperty(osty, "global_position", new Vector2(above.X, ctx.ArchitectFeet.Y), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            slam.TweenProperty(osty, "scale", new Vector2(big.X * 1.3f, big.Y * 0.7f), 0.06f);
            slam.TweenProperty(osty, "scale", big, 0.08f);
            slam.Parallel().TweenProperty(osty, "global_position", above, 0.15f);
            await W(0.1f);
            Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: i == 5);
            await W(0.2f);
        }
        var back = osty.CreateTween().SetParallel();
        back.TweenProperty(osty, "global_position", home, 0.4f);
        back.TweenProperty(osty, "scale", scale, 0.4f);
        await W(0.45f);
        if (spawned) osty.QueueFree();
    }

    private static (Node2D? Node, bool Spawned) OstyVisuals(FinaleActor actor)
    {
        if (actor.Player?.Osty is { IsDead: false } osty && osty.GetCreatureNode() is { } node && GodotObject.IsInstanceValid(node.Visuals))
        {
            return (node.Visuals, false);
        }
        if (actor.Visuals.GetParent() is not { } container) return (null, false);
        try
        {
            var visuals = ModelDb.Monster<Osty>().CreateVisuals();
            container.AddChild(visuals);
            visuals.Scale = actor.Visuals.Scale;
            return (visuals, true);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Osty visuals: {e.Message}");
            return (null, false);
        }
    }

    // ── Shion: afterimage dash, he bounces between her instant transmissions 5 times, then 10 energy blasts ──
    private static readonly Color ShionBlue = new(0.4f, 0.75f, 1f);

    private static async Task Shion(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        var trail = Afterimages(actor, ShionBlue);
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.15f);
        await W(0.15f);
        actor.Anim("Attack");
        Hit(ctx, hits, "vfx/vfx_heavy_blunt");
        var architect = ArchitectVisuals(ctx);
        var start = architect?.GlobalPosition ?? ctx.ArchitectFeet;
        var view = ctx.Viewport;
        for (var i = 0; i < 5; i++)
        {
            // He's sent flying somewhere; she's already there
            var to = new Vector2(
                start.X + (float)(ctx.Cosmetic.NextDouble() - 0.5) * view.Size.X * 0.35f,
                start.Y - 80f - (float)ctx.Cosmetic.NextDouble() * view.Size.Y * 0.3f);
            if (architect != null)
            {
                architect.CreateTween().TweenProperty(architect, "global_position", to, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            }
            Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
            actor.Fade(0f, 0.05f);
            await W(0.12f);
            var side = i % 2 == 0 ? 1f : -1f;
            actor.SnapTo(to + new Vector2(side * ctx.ArchitectBounds.Size.X * 0.55f, 40f));
            actor.Face(side < 0);
            SpeedBurst(actor.Center, ShionBlue);
            Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
            actor.Fade(1f, 0.05f);
            await W(0.08f);
            actor.Anim("Attack");
            Hit(ctx, hits, i % 2 == 0 ? "vfx/vfx_attack_blunt" : "vfx/vfx_heavy_blunt");
            await W(0.1f);
        }
        if (architect != null)
        {
            architect.CreateTween().TweenProperty(architect, "global_position", start, 0.25f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        }
        Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
        actor.ReturnHome(0f);
        actor.Visuals.Modulate = Colors.White;
        Beam(actor.Center, actor.Bounds.Size.Y * 1.4f, ShionBlue);
        StopAfterimages(trail);
        await W(0.35f);
        // 10 energy blasts, the recoil pushing her back to her place
        var recoilFrom = actor.Home + new Vector2(80f, 0f);
        actor.SnapTo(recoilFrom);
        for (var i = 0; i < 10; i++)
        {
            actor.Anim("Cast");
            Shoot(actor.Center, ctx.ArchitectCenter, ShionBlue, 70f, 0.15f);
            actor.SnapTo(recoilFrom.Lerp(actor.Home, (i + 1) / 10f));
            await W(0.15f);
            Hit(ctx, hits, "vfx/vfx_starry_impact", ShionBlue, big: i == 9);
            await W(0.06f);
        }
        actor.ReturnHome(0.2f);
        await W(0.3f);
    }

    // ── Seels: a hit sends him to the center; white screen, silhouettes, his copies pierce him; then it all lands ──
    private static async Task Seels(FinaleContext ctx, FinaleActor actor, List<FinaleActor> actors, FinaleHits hits)
    {
        actor.MoveTo(ctx.InFrontOfArchitect(actor), 0.15f);
        await W(0.15f);
        actor.Anim("Attack");
        Hit(ctx, hits, "vfx/vfx_attack_slash");
        var architect = ArchitectVisuals(ctx);
        var center = new Vector2(ctx.Viewport.GetCenter().X, ctx.ArchitectFeet.Y - 120f);
        if (architect != null) architect.CreateTween().TweenProperty(architect, "global_position", center, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        await W(0.3f);
        var white = Screen(Colors.White, behindCreatures: true, fadeIn: 0f);
        Silhouettes(true, actors);
        var targetCenter = ctx.ArchitectCenter;
        for (var i = 0; i < 6; i++)
        {
            // A copy of Seels (a dark streak) pierces him: no reaction yet
            var angle = (float)(ctx.Cosmetic.NextDouble() * Mathf.Tau);
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Streak(targetCenter - dir * 500f, targetCenter + dir * 500f, Colors.Black, 0.12f);
            actor.SnapTo(targetCenter + dir * 420f + new Vector2(0f, actor.Bounds.Size.Y * 0.5f));
            actor.Face(dir.X < 0);
            await W(0.13f);
        }
        Silhouettes(false, actors);
        FadeOutAndFree(white, 0.15f);
        actor.SnapTo(new Vector2(targetCenter.X, ctx.ArchitectFeet.Y + 40f));
        actor.Face(true);
        actor.Anim("Cast");
        await W(0.4f);
        while (hits.Left > 0)
        {
            Hit(ctx, hits, "vfx/vfx_bloody_impact", Blood);
            await W(0.08f);
            if (hits.Left <= 0) break;
        }
        await W(0.3f);
        actor.ReturnHome(0.3f);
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

    // ── Slal: paper spins, a jump, slow motion; the Architect is morphed into every Form ──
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

    private static async Task Slal(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        for (var i = 0; i < 3; i++)
        {
            // Paper turns: squash horizontally and flip
            var spin = actor.Visuals.CreateTween();
            var scale = actor.Visuals.Scale;
            spin.TweenProperty(actor.Visuals, "scale:x", 0f, 0.08f);
            spin.TweenProperty(actor.Visuals, "scale:x", scale.X, 0.08f);
            await W(0.18f);
        }
        actor.JumpTo(actor.Home + new Vector2(60f, 0f), 0.6f, 240f);
        await W(0.3f);
        await SlowMo(0.5f, 0.2f);
        actor.Anim("Cast");
        await W(0.3f);
        var storm = SlalVfx.StartFormStorm(ctx.ArchitectCreature);
        var architect = ArchitectVisuals(ctx);
        foreach (var icon in SlalForms())
        {
            SlalVfx.FormStormShift(storm, icon, buffSound: false);
            if (architect != null)
            {
                var s = architect.Scale;
                var bounce = architect.CreateTween();
                bounce.TweenProperty(architect, "scale", new Vector2(s.X * 1.15f, s.Y * 0.85f), 0.06f);
                bounce.TweenProperty(architect, "scale", s, 0.1f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }
            Hit(ctx, hits, null);
            await W(0.28f);
        }
        SlalVfx.EndFormStorm(storm);
        await W(0.3f);
        Hit(ctx, hits, "vfx/vfx_heavy_blunt", big: true);
        // Sent reeling
        actor.Anim("Hit");
        var reel = actor.Visuals.CreateTween().SetParallel();
        reel.TweenProperty(actor.Visuals, "rotation", -0.6f, 0.2f);
        reel.TweenProperty(actor.Visuals, "global_position", actor.Home + new Vector2(-120f, 0f), 0.25f);
        await W(0.5f);
        actor.ReturnHome(0.35f);
        await W(0.35f);
    }

    // ── Fry: the Valkyrs one by one, then a dash; the blade and the orbs explode ──
    private static async Task Fry(FinaleContext ctx, FinaleActor actor, FinaleHits hits)
    {
        actor.Anim("Cast");
        await W(0.3f);
        var architectNode = ctx.ArchitectNode;
        var extras = new List<Node>();
        try
        {
            // White: slowed, a clock over him
            await Valkyr(ValkyrVisuals.Valkyr.White, ctx, actor);
            if (architectNode != null) CreatureLook.SetSpeed(architectNode, "strife_finale", 0.3f);
            if (Clock(ctx) is { } clock) extras.Add(clock);
            // Noire: a shadowy aura and sweat
            await Valkyr(ValkyrVisuals.Valkyr.Noire, ctx, actor);
            if (Orb(ctx.ArchitectCenter, new Color(0.2f, 0.05f, 0.3f, 0.8f), ctx.ArchitectBounds.Size.X * 1.4f) is { } aura) extras.Add(aura);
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
            // Blue: a Sovereign Blade
            await Valkyr(ValkyrVisuals.Valkyr.Blue, ctx, actor);
            if (BladeSprite(actor) is { } blade) extras.Add(blade);
            // Violet: 5 Dark Orbs; Green: stronger
            await Valkyr(ValkyrVisuals.Valkyr.Violet, ctx, actor);
            var orbs = new List<Sprite2D>();
            for (var i = 0; i < 5; i++)
            {
                var angle = Mathf.Tau * i / 5f;
                if (Orb(actor.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 110f, new Color(0.6f, 0.2f, 0.8f), 70f) is { } orb) orbs.Add(orb);
            }
            extras.AddRange(orbs);
            await Valkyr(ValkyrVisuals.Valkyr.Green, ctx, actor);
            foreach (var orb in orbs) orb.CreateTween().TweenProperty(orb, "scale", orb.Scale * 1.8f, 0.3f);
            await W(0.3f);
            // The dash, slow motion, and it all explodes
            actor.MoveTo(ctx.BehindArchitect(actor), 0.12f, Tween.TransitionType.Expo, Tween.EaseType.In);
            Speedlines(actor);
            await W(0.12f);
            await SlowMo(0.5f, 0.15f);
            foreach (var orb in orbs)
            {
                orb.CreateTween().TweenProperty(orb, "global_position", ctx.ArchitectCenter, 0.12f);
            }
            await W(0.12f);
            Hit(ctx, hits, "vfx/vfx_attack_slash", new Color(0.4f, 0.7f, 1f));
            for (var i = 0; i < 3; i++)
            {
                Hit(ctx, hits, "vfx/vfx_starry_impact", new Color(0.6f, 0.2f, 0.8f), big: i == 2);
                await W(0.12f);
            }
        }
        finally
        {
            if (architectNode != null) CreatureLook.SetSpeed(architectNode, "strife_finale", null);
            foreach (var node in extras.Where(GodotObject.IsInstanceValid)) node.QueueFree();
        }
        await W(0.3f);
        actor.ReturnHome(0.3f);
        await W(0.3f);
    }

    /// <summary>A Valkyr pops up above Fry, flashes its color on the Architect, and goes.</summary>
    private static async Task Valkyr(ValkyrVisuals.Valkyr who, FinaleContext ctx, FinaleActor actor)
    {
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        Sprite2D? sprite = null;
        var path = Path.Join(MainFile.ResPath, "images", "valkyrs", who.ToString().ToLowerInvariant() + ".png");
        if (container != null && ResourceLoader.Exists(path))
        {
            sprite = new Sprite2D
            {
                Texture = GD.Load<Texture2D>(path),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = Vector2.One * 3f,
                Modulate = new Color(1f, 1f, 1f, 0f),
            };
            container.AddChild(sprite);
            sprite.GlobalPosition = actor.Center + new Vector2(60f, -actor.Bounds.Size.Y * 0.8f);
            var tween = sprite.CreateTween();
            tween.TweenProperty(sprite, "modulate:a", 1f, 0.1f);
            tween.TweenInterval(0.25f);
            tween.TweenProperty(sprite, "modulate:a", 0f, 0.15f);
            tween.TweenCallback(Callable.From(sprite.QueueFree));
        }
        Shoot(actor.Center, ctx.ArchitectCenter, ValkyrVisuals.ColorOf(who), 60f, 0.2f);
        await W(0.32f);
    }

    /// <summary>A clock face over the Architect, its hand turning slowly.</summary>
    private static Node2D? Clock(FinaleContext ctx)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var clock = new Node2D();
        var face = new Line2D { Width = 6f, DefaultColor = new Color(1f, 1f, 1f, 0.8f), Closed = true };
        for (var i = 0; i < 48; i++)
        {
            var a = Mathf.Tau * i / 48f;
            face.AddPoint(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 90f);
        }
        var hand = new Line2D { Width = 6f, DefaultColor = new Color(1f, 1f, 1f, 0.9f) };
        hand.AddPoint(Vector2.Zero);
        hand.AddPoint(new Vector2(0f, -70f));
        clock.AddChild(face);
        clock.AddChild(hand);
        container.AddChild(clock);
        clock.GlobalPosition = new Vector2(ctx.ArchitectCenter.X, ctx.ArchitectBounds.Position.Y - 40f);
        hand.CreateTween().SetLoops().TweenProperty(hand, "rotation", Mathf.Tau, 4f).AsRelative();
        return clock;
    }

    /// <summary>Come What May's sweat drops on the Architect's head.</summary>
    private static Node2D? Sweat(FinaleContext ctx)
    {
        if (ArchitectVisuals(ctx) is not { } visuals) return null;
        var path = Path.Join(MainFile.ResPath, "scenes", "fx", "tears.tscn");
        if (!ResourceLoader.Exists(path)) return null;
        var tears = GD.Load<PackedScene>(path).Instantiate<Node2D>();
        visuals.AddChild(tears);
        tears.Call("set_head", ShionVfx.HeadTop(ctx.ArchitectBounds, false) - visuals.GlobalPosition);
        tears.Call("set_stacks", 3);
        tears.Call("set_active", true);
        return tears;
    }

    /// <summary>A Sovereign Blade (a long bright shard) hovering over Fry.</summary>
    private static Node2D? BladeSprite(FinaleActor actor)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } container) return null;
        var blade = new Line2D
        {
            Width = 22f,
            DefaultColor = new Color(0.55f, 0.8f, 1f),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        blade.AddPoint(new Vector2(0f, -120f));
        blade.AddPoint(new Vector2(0f, 120f));
        container.AddChild(blade);
        blade.GlobalPosition = actor.Center + new Vector2(-70f, -60f);
        blade.Rotation = 0.5f;
        return blade;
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
            played = await GunvoltFinaleInterop.FinalXShredder(actor.Anchor, ctx.ArchitectCreature, () =>
            {
                if (hits.Left > 0) Hit(ctx, hits, "vfx/vfx_attack_slash", new Color(0.4f, 0.8f, 1f));
                return Task.CompletedTask;
            });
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
