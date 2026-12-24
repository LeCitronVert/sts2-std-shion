using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.TestSupport;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Gets the finale (<see cref="StrifeFinale"/>) ready ahead of time, so playing Finish This doesn't freeze the game while it
/// loads everything. Started when the players are granted their Finish This (<see cref="StrifeTodo1"/>), little by little:
/// <list type="number">
/// <item>The files the finale uses (characters, Finish This arts, effects, music) are loaded on the game's loading threads
/// and kept in memory.</item>
/// <item>The characters who aren't in the party are created, one at a time, drawn almost invisibly for a few frames (so the
/// graphics card has them too), then hidden until the finale takes them (<see cref="Take"/>).</item>
/// </list>
/// Nothing depends on it: whatever isn't ready when the card is played is loaded then, as before. Visual only.
/// </summary>
internal static class StrifeFinalePreload
{
    /// <summary>How many files load at the same time: one, like the game does for its effects' scenes.</summary>
    private const int MaxLoading = 1;

    /// <summary>Frames left to the game between two characters, and frames each one is drawn for.</summary>
    private const int GapFrames = 6;
    private const int DrawnFrames = 3;

    /// <summary>Too faint to be seen, but still drawn (at 0, the engine skips it).</summary>
    private const float DrawnAlpha = 0.004f;

    private static readonly List<Resource> Kept = [];
    private static readonly Dictionary<ModelId, NCreatureVisuals> Ready = [];

    /// <summary>The current preload; a newer one, or the end of the fight, replaces it and the old one stops.</summary>
    private static object? _run;
    private static bool _creating;

    public static void Start(IReadOnlyList<Player> players)
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.BackCombatVfxContainer is not { } container) return;
        Clear();
        var run = _run = new object();
        _creating = true;
        // Everything's let go with the room, finale or not
        var marker = new Node { Name = "StrifeFinalePreload" };
        marker.TreeExiting += () => { if (_run == run) Clear(); };
        container.AddChild(marker);
        var absent = StrifeFinale.AbsentCharacters(players.Select(p => p.Character.Id).ToHashSet());
        TaskHelper.RunSafely(Run(run, container, absent));
    }

    /// <summary>The finale starts: no more characters are created (it makes the missing ones itself).</summary>
    public static void StopCreating() => _creating = false;

    /// <summary>That character's visuals if they're ready, visible again (and already in the room); they're the caller's from then on.</summary>
    public static NCreatureVisuals? Take(CharacterModel character)
    {
        if (!Ready.Remove(character.Id, out var visuals) || !GodotObject.IsInstanceValid(visuals)) return null;
        visuals.ProcessMode = Node.ProcessModeEnum.Inherit;
        visuals.Visible = true;
        return visuals;
    }

    public static void Clear()
    {
        _run = null;
        _creating = false;
        foreach (var visuals in Ready.Values) if (GodotObject.IsInstanceValid(visuals)) visuals.QueueFree();
        Ready.Clear();
        Kept.Clear();
    }

    private static async Task Run(object run, Control container, IReadOnlyList<CharacterModel> absent)
    {
        var started = Time.GetTicksMsec();
        await LoadFiles(run, Files(absent));

        // Small pictures found through the game's own getters: one per frame
        foreach (var get in Pictures())
        {
            if (_run != run) return;
            try { if (get() is { } picture) Kept.Add(picture); }
            catch (Exception e) { MainFile.Logger.Warn($"[Strife] Finale preload: {e.Message}"); }
            await Frames(1);
        }

        foreach (var character in absent)
        {
            await Frames(GapFrames);
            if (_run != run || !_creating || !GodotObject.IsInstanceValid(container)) return;
            NCreatureVisuals visuals;
            try { visuals = character.CreateVisuals(); }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"[Strife] Finale preload: no visuals for {character.Id.Entry}: {e.Message}");
                continue;
            }
            visuals.Modulate = new Color(1f, 1f, 1f, DrawnAlpha);
            container.AddChild(visuals);
            visuals.Bounds.MouseFilter = Control.MouseFilterEnum.Ignore;
            visuals.GlobalPosition = container.GetViewportRect().GetCenter();
            Ready[character.Id] = visuals;
            await Frames(DrawnFrames);
            // Still ours: hidden and asleep (taken in the meantime: leave it alone)
            if (_run != run || !Ready.TryGetValue(character.Id, out var mine) || mine != visuals || !GodotObject.IsInstanceValid(visuals)) continue;
            visuals.Visible = false;
            visuals.ProcessMode = Node.ProcessModeEnum.Disabled;
        }
        MainFile.Logger.Info($"[Strife] Finale ready: {Kept.Count} files, {Ready.Count} characters in {Time.GetTicksMsec() - started} ms");
    }

    /// <summary>Loads files in the background and keeps them.</summary>
    private static async Task LoadFiles(object run, IEnumerable<string> paths)
    {
        var waiting = new Queue<string>(paths.Distinct().Where(p => ResourceLoader.Exists(p)));
        var loading = new List<string>();
        while (waiting.Count > 0 || loading.Count > 0)
        {
            while (_run == run && loading.Count < MaxLoading && waiting.TryDequeue(out var next))
            {
                if (ResourceLoader.LoadThreadedRequest(next) == Error.Ok) loading.Add(next);
            }
            await Frames(1);
            for (var i = loading.Count - 1; i >= 0; i--)
            {
                var status = ResourceLoader.LoadThreadedGetStatus(loading[i]);
                if (status == ResourceLoader.ThreadLoadStatus.InProgress) continue;
                // Always collected, even when stopped: an uncollected request would stay in memory
                if (status == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(loading[i]) is { } file && _run == run)
                {
                    Kept.Add(file);
                }
                loading.RemoveAt(i);
            }
            if (_run != run) waiting.Clear();
        }
    }

    private static async Task Frames(int count)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        for (var i = 0; i < count; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static string Mod(params string[] path) => Path.Join([MainFile.ResPath, .. path]);

    private static IEnumerable<string> Files(IReadOnlyList<CharacterModel> absent)
    {
        // The music starts with the card
        yield return StrifeMusic.FinishThisPhase;

        // The characters' scenes: the base game's, and this mod's
        foreach (var character in absent) yield return SceneHelper.GetScenePath("creature_visuals/" + character.Id.Entry.ToLowerInvariant());
        foreach (var name in new[] { "shion", "seels", "slal" })
        {
            if (absent.Any(c => c.Id.Entry.Contains(name, StringComparison.OrdinalIgnoreCase))) yield return Mod("scenes", $"{name}_character.tscn");
        }

        // What the attacks bring in
        foreach (var fx in new[]
                 {
                     "vfx_attack_blunt", "vfx_attack_slash", "vfx_attack_lightning", "vfx_heavy_blunt", "vfx_bloody_impact", "vfx_starry_impact",
                     "vfx_minion_dive_bomb", "vfx_hyperbeam", "vfx_hyperbeam_impact", "vfx_fire_burst", "sovereign_blade",
                 })
        {
            yield return SceneHelper.GetScenePath("vfx/" + fx);
        }
        yield return SceneHelper.GetScenePath("creature_visuals/osty");
        foreach (var orb in new[] { "lightning_orb", "frost_orb", "dark_orb", "plasma_orb", "glass_orb" })
        {
            yield return SceneHelper.GetScenePath("orbs/orb_visuals/" + orb);
        }
        foreach (var fx in new[] { "afterimage", "come_what_may_speedlines", "energy_blast", "spirit_burst_strike", "impact_frame", "berserk_sparks", "tears" })
        {
            yield return Mod("scenes", "fx", fx + ".tscn");
        }
        yield return Mod("scenes", "fx", "impact_silhouette.gdshader");
        foreach (var valkyr in Enum.GetNames<ValkyrVisuals.Valkyr>()) yield return Mod("images", "valkyrs", valkyr.ToLowerInvariant() + ".png");
        yield return StrifeFinaleAttacks.FoolArrowFront;
        yield return StrifeFinaleAttacks.FoolArrowBack;
        // Exalted Glory's allies (only exist with the Euden mod)
        foreach (var ally in new[] { "elisanne", "ranzal", "cleo", "luca" }) yield return $"res://{EudenInterop.ModId}/scenes/{ally}_model.tscn";
    }

    private static IEnumerable<Func<Resource?>> Pictures()
    {
        var cards = ModelDb.AllCharacters.Select(FinishThisCards.For).Concat(FinishThisCards.Ancients).DistinctBy(c => c.Id);
        foreach (var card in cards) yield return () => card.Portrait;
        // Shion's other look
        yield return () => GD.Load<Texture2D>(FinishThisShion.BerserkArt);
        foreach (var form in StrifeFinaleAttacks.SlalFormIcons()) yield return form;
    }
}
