using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// The Architect finale (since 2026-12-08), played by <see cref="FinishThisCard"/> on every client:
/// <list type="number">
/// <item>ALL dead players are revived (1 HP), so they take part as themselves.</item>
/// <item>Health bars (buffs and Ring bars included), Ring gauges and the Gunvolt mod's HUD are hidden throughout
/// (<see cref="FinaleUi"/>).</item>
/// <item>The played card stays in the middle. One by one, the other players, then every character who isn't in the party
/// (they appear next to the players), show up and their Finish This flies in to form a circle around it.</item>
/// <item>The ancients are heard (Neow, Vakuu, Tezcatara) and their Finish This join the circle.</item>
/// <item>The circle spins; the Architect reacts (a random FINALE_REACTION line).</item>
/// <item>The cards stack behind the played one, then everyone does their super attack, one after the other
/// (<see cref="StrifeFinaleAttacks"/>), and the ancients' cards a volley of explosions. The damage numbers add up to
/// exactly the damage he took this fight (<see cref="StrifeArchitect.TotalDamage"/>).</item>
/// <item>Fade to white: he "dies" (in-story he survives) and the fight is won; the rewards screen is skipped under the white,
/// straight into Cosmo's ending (<see cref="CosmoEnding"/>).</item>
/// </list>
/// Visuals only, except his defeat at the end. The waits are game waits and the cosmetic randomness is seeded from the
/// fight, so every client goes through it the same way.
/// </summary>
public static class StrifeFinale
{
    private const float CardScale = 0.55f;
    private const float CircleRadius = 330f;
    private const float GatherTime = 0.6f;
    private const float SpinTime = 2.6f;
    private const float ArriveTime = 0.2f;
    /// <summary>Between one card leaving for the circle and the next character showing up.</summary>
    private const float ArrivalGap = 0.35f;
    /// <summary>Stepping in front of the player character before their attack, and back.</summary>
    private const float StepTime = 0.18f;
    /// <summary>The final hurt's speed (slow motion), and how long the white takes to cover it.</summary>
    private const float FinalHurtSpeed = 0.15f;
    private const float FinalFadeTime = 1.8f;
    /// <summary>A Finish This shown in the middle before its attack.</summary>
    private const float PlayedScale = 0.85f;
    private const float PlayedFlyTime = 0.25f;
    private const float PlayedHoldTime = 0.5f;
    /// <summary>The ancients' cards, side by side in the middle.</summary>
    private const float AncientScale = 0.7f;
    private const float AncientSpacing = 270f;

    private static readonly IReadOnlyList<string> AncientSfx =
    [
        "event:/sfx/npcs/neow/neow_welcome",
        //todo : Vakuu and Tezcatara have no voice sfx in the game: stand-ins
        "event:/sfx/enemy/enemy_attacks/spectral_knight/spectral_knight_soul_flame",
        "event:/sfx/characters/attack_fire",
    ];

    /// <summary>Whether a finale is playing (for other visuals to stay out of the way).</summary>
    public static bool Playing { get; private set; }

    public static async Task Play(FinishThisCard played, StrifeArchitect architect)
    {
        if (Playing || architect.Creature.IsDead) return;

        // The Finale music starts with the card, not with the phase
        StrifeMusic.FinaleStarted = true;
        StrifeMusic.Refresh();

        // 0. ALL dead players come back first (at 1 HP, like the game's own revive), so they join the finale as
        // themselves rather than as stand-ins. Game state: done on every client, visuals or not.
        if (architect.Creature.CombatState is { } reviveState)
        {
            var dead = reviveState.Players.Where(p => p.Creature.IsDead).ToList();
            foreach (var player in dead) await CreatureCmd.Heal(player.Creature, 1m);
            // Their revive animation (fade out and back in) finishes before the cast is built
            if (dead.Count > 0 && !TestMode.IsOn) await FinaleFx.W(0.5f);
        }

        if (TestMode.IsOn || NCombatRoom.Instance is null || architect.Creature.CombatState is not { } combatState)
        {
            await architect.DefeatByFinale();
            return;
        }

        Playing = true;
        var total = architect.TotalDamage;
        var seed = unchecked((int)(total * 31 + combatState.RoundNumber));
        var ctx = new FinaleContext(architect, new Random(seed));
        var actors = new List<FinaleActor>();
        var cards = new List<NCard>();
        try
        {
            // No health bars, buffs, Ring bars or Gunvolt HUD during the finale
            FinaleUi.Hide();
            FinaleFx.RememberArchitect(ctx);
            StrifeFinalePreload.StopCreating();
            var cast = BuildCast(played, combatState.Players, ctx, actors);
            var center = PlayedCardCenter(played, ctx);

            // 1. One by one, the others arrive (the characters who aren't here appear next to the players) and their
            // Finish This flies to the circle around the played one
            var slots = cast.Count(c => c.Card != played) + FinishThisCards.Ancients.Count;
            var index = 0;
            foreach (var member in cast.Where(c => c.Card != played))
            {
                if (member.Actor is { } actor)
                {
                    if (actor.Spawned)
                    {
                        actor.Fade(1f, ArriveTime);
                        FinaleFx.Beam(actor.Center, actor.Bounds.Size.Y * 1.3f, Colors.White);
                    }
                    FinaleFx.Flash(actor.Center, new Color(1f, 1f, 1f, 0.6f), actor.Bounds.Size.X * 1.3f, 0.35f);
                    actor.Anim("Cast");
                    await FinaleFx.W(ArriveTime);
                }
                if (CreateCard(member.Card, member.Actor?.Center ?? center) is { } node)
                {
                    cards.Add(node);
                    FlyToCircle(node, center, index++, slots);
                }
                await FinaleFx.W(ArrivalGap);
            }
            await FinaleFx.W(0.3f);

            // 2. The ancients are heard, and their cards join
            var owner = played.Owner;
            for (var i = 0; i < FinishThisCards.Ancients.Count; i++)
            {
                SfxCmd.Play(AncientSfx[Math.Min(i, AncientSfx.Count - 1)]);
                var ancient = owner.Creature.CombatState!.CreateCard(FinishThisCards.Ancients[i], owner);
                var from = new Vector2(center.X + (i - 1) * 300f, ctx.Viewport.Position.Y - 200f);
                if (CreateCard(ancient, from) is { } node)
                {
                    cards.Add(node);
                    FlyToCircle(node, center, index++, slots);
                }
                await FinaleFx.W(0.45f);
            }
            await FinaleFx.W(GatherTime);

            // 3. They spin together, and he reacts
            Spin(cards, center, slots);
            await FinaleFx.W(0.5f);
            architect.SayFinaleReaction();
            await FinaleFx.W(SpinTime - 0.5f);

            // 4. They stack behind the played card, then everyone attacks
            for (var i = 0; i < cards.Count; i++)
            {
                var node = cards[i];
                if (!GodotObject.IsInstanceValid(node)) continue;
                node.ZIndex = -1 - i;
                var tween = node.CreateTween().SetParallel();
                tween.TweenProperty(node, "global_position", center + new Vector2(10f + i * 4f, 10f + i * 4f), 0.35)
                    .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                tween.TweenProperty(node, "rotation", 0f, 0.35);
            }
            await FinaleFx.W(0.6f);
            foreach (var node in cards) FinaleFx.FadeOutAndFree(node, 0.3f);
            if (NCard.FindOnTable(played, PileType.Play) is { } playedNode) FinaleFx.FadeOutAndFree(playedNode, 0.3f);
            cards.Clear();
            await FinaleFx.W(0.3f);

            // Everyone else, then the ancients' volley, and the player character last. Each steps forward in front of
            // the player character, their card shows in the middle as if played, they attack, then go back behind them
            var lead = cast.FirstOrDefault(c => c.Card == played)?.Actor;
            var attackers = cast.Where(c => c.Actor != null).OrderBy(c => c.Card == played ? 1 : 0).ToList();
            var shares = Split(total, attackers.Count + 1, ctx.Cosmetic);
            var others = attackers.Count(c => c.Card != played);
            for (var i = 0; i < others; i++)
                await Attack(ctx, attackers[i], lead, center, actors, shares[i], seed + i * 7919);
            var ancientsHits = new FinaleHits(shares[^1], StrifeFinaleAttacks.AncientVolleyHits, seed - 1);
            await ShowAncients(ctx, owner, center);
            await StrifeFinaleAttacks.AncientVolley(ctx, owner, ancientsHits);
            FinaleFx.Flush(ctx, ancientsHits);
            if (others < attackers.Count)
            {
                await FinaleFx.W(0.45f);
                await Attack(ctx, attackers[others], lead, center, actors, shares[others], seed + others * 7919, last: true);
            }

            // 5. His hurt animation once more, in slow motion, as the screen fades to white (it stays up until Cosmo's
            // ending: StrifeTransition.EnterEnding fades it away)
            FinaleFx.SlowHurt(ctx, FinalHurtSpeed);
            await FinaleFx.W(0.25f);
            await StrifeWhiteout.FadeIn(FinalFadeTime);
            await FinaleFx.W(0.3f);
        }
        finally
        {
            foreach (var node in cards) if (GodotObject.IsInstanceValid(node)) node.QueueFree();
            foreach (var actor in actors) actor.Release();
            FinaleFx.EndIsolate();
            FinaleUi.Restore();
            StrifeFinalePreload.Clear();
            FinaleFx.ResetArchitect(ctx, 0f);
            Engine.TimeScale = 1.0;
            Playing = false;
        }

        // The fight's rewards are never offered (StrifeFinaleSkipRewardsPatch), and the player is ready for Cosmo's ending
        // right away: no waiting for the fight to wrap up under the white
        SkipRewardsPending = !TestMode.IsOn;
        await architect.DefeatByFinale();
        if (!TestMode.IsOn) RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
    }

    /// <summary>
    /// Set once the finale's fight is won: its rewards are never offered (no rewards screen over Cosmo's ending). Cleared
    /// once they would have been, and for a new run.
    /// </summary>
    internal static bool SkipRewardsPending { get; set; }

    /// <summary>
    /// One attack: they step forward in front of the player character (not the player character themself), their card
    /// shows in the middle as if played, they do their finale attack, then go back behind the player character.
    /// </summary>
    private static async Task Attack(FinaleContext ctx, CastMember member, FinaleActor? lead, Vector2 center,
        List<FinaleActor> actors, long share, int seed, bool last = false)
    {
        var actor = member.Actor!;
        if (lead != null && actor != lead)
        {
            actor.StepForward(StepSpot(lead, actor), StepTime);
            await FinaleFx.W(StepTime);
        }
        await ShowPlayed(member.Card, actor.Center, center);

        var budget = new FinaleHits(share, StrifeFinaleAttacks.HitCount(actor), seed);
        try { await StrifeFinaleAttacks.Play(ctx, actor, actors, budget); }
        catch (Exception e) { MainFile.Logger.Error($"[Strife] Finale attack of {actor.Character.Id.Entry} failed: {e}"); }
        FinaleFx.Flush(ctx, budget);
        actor.StepBack(StepTime);
        // The last one leaves him where it sent him, for the final hurt
        if (last) return;
        FinaleFx.ResetArchitect(ctx, 0.25f);
        await FinaleFx.W(0.45f);
    }

    /// <summary>Their Finish This, from them to the middle, big, as if played; then it fades.</summary>
    private static async Task ShowPlayed(FinishThisCard card, Vector2 from, Vector2 center)
    {
        if (CreateCard(card, from) is not { } node)
        {
            await FinaleFx.W(0.3f);
            return;
        }
        node.ZIndex = 10;
        SfxCmd.Play(CardPlaySfx);
        var tween = node.CreateTween().SetParallel();
        tween.TweenProperty(node, "global_position", center, PlayedFlyTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(node, "scale", Vector2.One * PlayedScale, PlayedFlyTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        await FinaleFx.W(PlayedFlyTime + PlayedHoldTime);
        FinaleFx.FadeOutAndFree(node, 0.2f);
        await FinaleFx.W(0.1f);
    }

    /// <summary>
    /// The ancients' Finish This, played together: they come down to the middle side by side (power sound), stay a
    /// moment, then fly into the Architect, where their explosions follow.
    /// </summary>
    private static async Task ShowAncients(FinaleContext ctx, Player owner, Vector2 center)
    {
        if (owner.Creature.CombatState is not { } combatState) return;
        var nodes = new List<NCard>();
        var count = FinishThisCards.Ancients.Count;
        for (var i = 0; i < count; i++)
        {
            var card = combatState.CreateCard(FinishThisCards.Ancients[i], owner);
            var offset = (i - (count - 1) / 2f) * AncientSpacing;
            if (CreateCard(card, new Vector2(center.X + offset, ctx.Viewport.Position.Y - 200f)) is not { } node) continue;
            node.ZIndex = 10;
            nodes.Add(node);
            SfxCmd.Play(CardPlaySfx);
            var tween = node.CreateTween().SetParallel();
            tween.TweenProperty(node, "global_position", center + new Vector2(offset, 0f), PlayedFlyTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(node, "scale", Vector2.One * AncientScale, PlayedFlyTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            await FinaleFx.W(0.15f);
        }
        await FinaleFx.W(PlayedFlyTime + PlayedHoldTime + 0.2f);
        foreach (var node in nodes.Where(GodotObject.IsInstanceValid))
        {
            var tween = node.CreateTween().SetParallel();
            tween.TweenProperty(node, "global_position", ctx.ArchitectCenter, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(node, "scale", Vector2.One * 0.15f, 0.25f);
            tween.TweenProperty(node, "modulate:a", 0f, 0.25f);
            tween.Chain().TweenCallback(Callable.From(node.QueueFree));
        }
        await FinaleFx.W(0.25f);
    }

    /// <summary>In front of (to the right of) the player character, a little lower.</summary>
    private static Vector2 StepSpot(FinaleActor lead, FinaleActor actor)
    {
        var bounds = lead.Bounds;
        return new Vector2(bounds.End.X + actor.Bounds.Size.X * 0.15f, lead.Home.Y + 20f);
    }

    private sealed record CastMember(FinishThisCard Card, FinaleActor? Actor);

    /// <summary>
    /// Who takes part: the player who played it first, then the other players, then every playable character who isn't in
    /// the party (spawned next to the players, in two rows going left).
    /// </summary>
    private static List<CastMember> BuildCast(FinishThisCard played, IReadOnlyList<Player> players, FinaleContext ctx, List<FinaleActor> actors)
    {
        var cast = new List<CastMember>();
        var owner = played.Owner;
        var combatState = owner.Creature.CombatState!;
        foreach (var player in players.OrderBy(p => p == owner ? 0 : 1))
        {
            // A dead player's character comes back for it like the ones who aren't here (below)
            if (FinaleActor.ForPlayer(player) is not { } actor)
            {
                if (player == owner) cast.Add(new CastMember(played, null));
                continue;
            }
            actors.Add(actor);
            var card = player == owner ? played : combatState.CreateCard(FinishThisCards.For(player.Character), player);
            cast.Add(new CastMember((FinishThisCard)card, actor));
        }

        var present = actors.Select(a => a.Character.Id).ToHashSet();
        var absent = AbsentCharacters(present);

        var container = ctx.BackLayer;
        var reference = actors.FirstOrDefault()?.Visuals;
        if (container == null || reference == null) return cast;
        var leftmost = actors.Min(a => a.Bounds.Position.X);
        var feetY = actors.Max(a => a.Home.Y);
        var scale = reference.Scale;
        var left = ctx.Viewport.Position.X + 90f;
        var perRow = Math.Max(1, (absent.Count + 1) / 2);
        var step = Math.Max(70f, (leftmost - left) / (perRow + 0.5f));
        for (var i = 0; i < absent.Count; i++)
        {
            var row = i % 2;
            var column = i / 2;
            var at = new Vector2(leftmost - step * (column + 0.6f) - row * step * 0.5f, feetY - row * 70f);
            var rowScale = row == 0 ? scale : scale * 0.85f;
            if (FinaleActor.Spawn(absent[i], container, at, rowScale, owner.Creature) is not { } actor) continue;
            actors.Add(actor);
            // A dead player's card stays theirs; the others are made for the occasion
            var cardOwner = players.FirstOrDefault(p => p.Character.Id == absent[i].Id && p != owner) ?? owner;
            var card = (FinishThisCard)combatState.CreateCard(FinishThisCards.For(absent[i]), cardOwner);
            // Shion and the duo come as one of their two looks, 50/50 (seeded: the same on every client)
            if (absent[i] is Character.ShionTheBruiser)
            {
                card.FinaleVariant = ctx.Cosmetic.Next(2) == 0;
                if (card.FinaleVariant == true) BerserkSparks(actor);
            }
            else if (absent[i].Id.Entry == FinishThisCards.GunvoltId)
            {
                card.FinaleVariant = ctx.Cosmetic.Next(2) == 0 && GunvoltFinaleInterop.MakeSpawnedBerserk(actor.Visuals);
            }
            cast.Add(new CastMember(card, actor));
        }
        return cast;
    }

    /// <summary>Every playable character but the <paramref name="present"/> ones: they're spawned for the finale.</summary>
    internal static List<CharacterModel> AbsentCharacters(IReadOnlySet<ModelId> present) => ModelDb.AllCharacters
        .Where(c => c.IsPlayable && c is not RandomCharacter && !present.Contains(c.Id))
        .DistinctBy(c => c.Id)
        .ToList();

    /// <summary>Berserk Shion's sparks around a spawned Shion (freed with her).</summary>
    private static void BerserkSparks(FinaleActor actor)
    {
        var path = Path.Join(MainFile.ResPath, "scenes", "fx", "berserk_sparks.tscn");
        if (!ResourceLoader.Exists(path) || !actor.IsValid) return;
        try
        {
            var sparks = GD.Load<PackedScene>(path).Instantiate<Node2D>();
            actor.Visuals.AddChild(sparks);
            var bounds = actor.Visuals.Bounds;
            sparks.Call("set_area", new Rect2(bounds.Position, bounds.Size).Grow(20f));
            sparks.Call("set_active", true);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"[Strife] Finale: no Berserk sparks: {e.Message}");
        }
    }

    /// <summary>Where the played card sits while it resolves (global, in the UI's space).</summary>
    private static Vector2 PlayedCardCenter(FinishThisCard played, FinaleContext ctx)
    {
        if (NCard.FindOnTable(played, PileType.Play) is { } node && GodotObject.IsInstanceValid(node)) return node.GlobalPosition;
        return ctx.Viewport.GetCenter();
    }

    private static NCard? CreateCard(CardModel model, Vector2 at)
    {
        if (NCombatRoom.Instance?.Ui is not { } ui || NCard.Create(model) is not { } node) return null;
        ui.AddChildSafely(node);
        node.UpdateVisuals(PileType.Play, CardPreviewMode.Normal);
        node.GlobalPosition = at;
        node.Scale = Vector2.One * 0.2f;
        return node;
    }

    private static Vector2 CirclePoint(Vector2 center, int index, int count, float turn = 0f)
    {
        var angle = -Mathf.Pi / 2f + Mathf.Tau * index / Math.Max(1, count) + turn;
        return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.75f) * CircleRadius;
    }

    /// <summary>The base game's "power got" sound (a Power card flying into play).</summary>
    private const string CardPlaySfx = "event:/sfx/ui/cards/card_movement_B_power";

    private static void FlyToCircle(NCard node, Vector2 center, int index, int count)
    {
        SfxCmd.Play(CardPlaySfx);
        var tween = node.CreateTween().SetParallel();
        tween.TweenProperty(node, "global_position", CirclePoint(center, index, count), GatherTime)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(node, "scale", Vector2.One * CardScale, GatherTime);
    }

    /// <summary>The circle turns twice, speeding up then slowing down.</summary>
    private static void Spin(List<NCard> cards, Vector2 center, int count)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            var node = cards[i];
            if (!GodotObject.IsInstanceValid(node)) continue;
            var index = i;
            var tween = node.CreateTween();
            tween.TweenMethod(Callable.From<float>(turn =>
            {
                if (!GodotObject.IsInstanceValid(node)) return;
                node.GlobalPosition = CirclePoint(center, index, count, turn);
                node.Rotation = Mathf.Sin(turn * 2f) * 0.12f;
            }), 0f, Mathf.Tau * 2f, SpinTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
    }

    /// <summary>Splits the total among the attackers, unevenly (as the base game's Architect does), adding up exactly.</summary>
    private static long[] Split(long total, int parts, Random rng)
    {
        var weights = Enumerable.Range(0, parts).Select(_ => 0.7 + rng.NextDouble() * 0.6).ToArray();
        var sum = weights.Sum();
        var shares = new long[parts];
        long given = 0;
        for (var i = 0; i < parts - 1; i++)
        {
            shares[i] = (long)(total * weights[i] / sum);
            given += shares[i];
        }
        shares[^1] = Math.Max(0, total - given);
        return shares;
    }
}

/// <summary>
/// The Architect finale's rewards (under the white) are never offered: no rewards screen, no victory sound, no click.
/// The player was already marked ready, right after the final blow. See <see cref="StrifeFinale"/>.
/// </summary>
[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Rooms.CombatRoom), nameof(MegaCrit.Sts2.Core.Rooms.CombatRoom.OfferRoomEndRewards))]
public static class StrifeFinaleSkipRewardsPatch
{
    [HarmonyLib.HarmonyPrefix]
    public static bool Prefix(MegaCrit.Sts2.Core.Rooms.CombatRoom __instance, ref Task __result)
    {
        if (!StrifeFinale.SkipRewardsPending || __instance.Encounter is not StrifeArchitectEncounter) return true;
        StrifeFinale.SkipRewardsPending = false;
        __result = Task.CompletedTask;
        return false;
    }
}
