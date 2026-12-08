using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// Act 4's music, played through BaseLib's ModAudio (looping) instead of the game's FMOD act music:
/// <list type="bullet">
/// <item>"All Clear" from the Chaos Emeralds cutscene on, and everywhere in Act 4 outside of fights.</item>
/// <item>Each track loops between its own points (<see cref="LoopPoints"/>).</item>
/// <item>In a fight with Super Form: "Egg Reverie" (since 2026-12-08 also at 0 Rings: the "no Rings" track was removed).</item>
/// <item>Cosmo's ending (<see cref="CosmoEnding"/>): "cosmo_ending.mp3".</item>
/// <item>The Architect's Finish This phase, once a Finish This is played (<see cref="FinaleStarted"/>):
/// <see cref="FinishThisPhase"/> (since 2026-12-08: Undertale's "Finale", 3-minute version), Super Form or not.</item>
/// </list>
/// Visual/audio only: never touches the game state.
/// </summary>
public static class StrifeMusic
{
    private static string Audio(string folder, string file) => Path.Join(MainFile.ResPath, "audio", folder, file);

    public static readonly string AllClear = Audio("music", "all_clear.mp3");
    public static readonly string EggReverie = Audio("music", "egg_reverie.mp3");
    public static readonly string FinishThisPhase = Audio("music", "finish_this_phase.mp3");
    public static readonly string TransformSfx = Audio("sfx", "s3k_6a.wav");
    public static readonly string GameOver = Audio("music", "game_over.mp3");

    /// <summary>Custom loop points, in seconds: when a track reaches LoopEnd, it jumps back to LoopStart.</summary>
    private static readonly Dictionary<string, (double LoopStart, double LoopEnd)> LoopPoints = new()
    {
        [AllClear] = (0.0, 53.0),
        [EggReverie] = (3.0, 2 * 60 + 52.0),
        // Measured on the file: 1:11-1:30 repeats note for note 121.321 s later (before the fade-out at ~3:32),
        // so 3:21.321 jumps seamlessly back to 1:20 (the loud section, past the intro).
        [FinishThisPhase] = (80.0, 80.0 + 121.321),
    };

    private static string? _current;
    private static AudioStreamPlayer? _player;
    private static bool _loopWatcherConnected;

    /// <summary>Set during the end-of-Act-3 cutscene, before Act 4 is part of the run.</summary>
    public static bool CutsceneActive { get; set; }

    private static bool IsPlaying => _player != null && GodotObject.IsInstanceValid(_player) && _player.IsInsideTree();

    /// <summary>Set once the Act 4 Architect is "defeated": no more music for the rest of the run.</summary>
    public static bool Silenced { get; set; }

    /// <summary>
    /// Set once a Finish This is played (<see cref="StrifeFinale.Play"/>): only then does <see cref="FinishThisPhase"/>
    /// start; until then the Finish This phase keeps the fight's track. Reset on the next RunManager.Launch.
    /// </summary>
    public static bool FinaleStarted { get; set; }

    /// <summary>Picks the track for the current situation, and switches to it if needed.</summary>
    public static void Refresh()
    {
        // Cosmo's ending has its own song, even after the Architect's defeat silenced the rest
        if (StrifeRun.State?.CurrentRoom is MegaCrit.Sts2.Core.Rooms.EventRoom { CanonicalEvent: CosmoEnding })
        {
            Play(CosmoEnding.Music);
            return;
        }
        if (Silenced)
        {
            Stop();
            return;
        }
        var state = StrifeRun.State;
        if (!CutsceneActive && !StrifeAct.IsStrife(state))
        {
            if (_current != null) Stop();
            return;
        }

        var track = AllClear;
        var me = state == null ? null : LocalContext.GetMe(state.Players);
        if (!CutsceneActive && me != null && CombatManager.Instance.IsInProgress)
        {
            if (FinaleStarted && StrifeArchitect.Of(me) is { InFinishPhase: true }) track = FinishThisPhase;
            else if (me.Creature.HasPower<SuperFormPower>()) track = EggReverie;
        }
        Play(track);
    }

    private static void Play(string path)
    {
        if (_current == path && IsPlaying) return;
        if (!ResourceLoader.Exists(path)) return;

        NRunMusicController.Instance?.StopMusic();
        // Removed first: BaseLib's ModAudio throws ("Collection was modified") when it replaces a playing music track
        // itself, which left the music silent until the next switch
        Stop();
        var sound = new ModSound(path, ModAudio.SoundType.Music);
        var loopStart = LoopPoints.TryGetValue(path, out var points) ? points.LoopStart : 0.0;
        // Looping at the end of the file is only a fallback: WatchLoop jumps back at LoopEnd
        switch (sound.GetOrLoadStream())
        {
            case AudioStreamMP3 mp3:
                mp3.Loop = true;
                mp3.LoopOffset = loopStart;
                break;
            case AudioStreamOggVorbis ogg:
                ogg.Loop = true;
                ogg.LoopOffset = loopStart;
                break;
        }
        _player = ModAudio.PlaySoundInRun(sound);
        _current = path;
        ConnectLoopWatcher();
    }

    private static void ConnectLoopWatcher()
    {
        if (_loopWatcherConnected || Engine.GetMainLoop() is not SceneTree tree) return;
        tree.ProcessFrame += WatchLoop;
        _loopWatcherConnected = true;
    }

    /// <summary>Every frame: once the current track passes its LoopEnd, seek back to its LoopStart.</summary>
    private static void WatchLoop()
    {
        if (_current == null || !IsPlaying || !_player!.Playing) return;
        if (!LoopPoints.TryGetValue(_current, out var points)) return;
        var position = _player.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix();
        if (position >= points.LoopEnd) _player.Seek((float)(points.LoopStart + (position - points.LoopEnd)));
    }

    public static void Stop()
    {
        if (IsPlaying)
        {
            _player!.Stop();
            _player.GetParent()?.RemoveChild(_player);
        }
        _player = null;
        _current = null;
    }

    /// <summary>
    /// Losing the Act 4 Architect fight: Sonic's game over jingle instead of the game's (played once, not looping).
    /// Not through <see cref="Play"/>: RunManager.OnEnded stops the Act 4 music right after (StrifeScoresRunEndPatch).
    /// </summary>
    public static bool TryPlayArchitectGameOver()
    {
        if (StrifeRun.State is not { } state || !state.Players.Any(StrifeArchitect.InArchitectFight)) return false;
        if (!ResourceLoader.Exists(GameOver)) return false;

        // Silenced for the rest of the run: any later Refresh (music controller hooks, Rings changes as the fight is
        // torn down) would otherwise start the fight track over the jingle. The jingle's player isn't _player, so
        // Refresh's Stop() leaves it alone. Reset on the next RunManager.Launch.
        Silenced = true;
        Stop();
        var sound = new ModSound(GameOver, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = false;
        ModAudio.PlaySoundInRun(sound);
        return true;
    }

    public static void PlayTransformSfx()
    {
        if (ResourceLoader.Exists(TransformSfx)) new ModSound(TransformSfx).Play();
    }
}

/// <summary>In Act 4, the game's own act/room music stays off: <see cref="StrifeMusic"/> plays instead.</summary>
[HarmonyPatch(typeof(NRunMusicController))]
public static class StrifeMusicControllerPatches
{
    private static bool ShouldSkip()
    {
        if (!StrifeMusic.CutsceneActive && !StrifeAct.IsStrife(StrifeRun.State)) return false;
        StrifeMusic.Refresh();
        return true;
    }

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateMusic))]
    public static bool UpdateMusic() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateTrack), new Type[] { })]
    public static bool UpdateTrack() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateAmbience))]
    public static bool UpdateAmbience() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.ToggleMerchantTrack))]
    public static bool ToggleMerchantTrack() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.PlayCustomMusic))]
    public static bool PlayCustomMusic() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateCustomTrack))]
    public static bool UpdateCustomTrack() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateMusicParameter))]
    public static bool UpdateMusicParameter() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.TriggerEliteSecondPhase))]
    public static bool TriggerEliteSecondPhase() => !ShouldSkip();

    // After a rest site option, the campfire's FMOD ambience "goes out". In Act 4 it was never started and its act bank
    // is unloaded (StopMusic), and calling it crashed the game natively (after a Smith).
    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.TriggerCampfireGoingOut))]
    public static bool TriggerCampfireGoingOut() => !ShouldSkip();

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.StopCustomMusic))]
    public static bool StopCustomMusic() => !ShouldSkip();
}

/// <summary>
/// Swaps the game over music for <see cref="StrifeMusic.GameOver"/> when the players die to the Act 4 Architect. On the
/// true victory (after Cosmo's ending), no game over sound or music at all.
/// </summary>
[HarmonyPatch(typeof(NAudioManager), nameof(NAudioManager.PlayMusic))]
public static class StrifeGameOverMusicPatch
{
    private const string GameOverEvent = "event:/temp/sfx/game_over";

    [HarmonyPrefix]
    public static bool Prefix(string music)
    {
        if (music != GameOverEvent) return true;
        if (StrifeVictory.IsStrifeWin) return false;
        return !StrifeMusic.TryPlayArchitectGameOver();
    }
}
