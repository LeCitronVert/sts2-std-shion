using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Saves;
using ShionTheBruiser.ShionTheBruiserCode.Character;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Character select themes for the quatuor (audio/char_select/(name).mp3, looped), like the Gunvolt mod's TitleMusic:
/// a character's theme plays while their button is hovered or selected, with the menu music muted meanwhile.
/// Leaving a hovered character goes back to the selected one's theme (if it's one of ours), or stops (menu music back).
/// It also stops when someone else is picked, the screen is left, or a run starts.
/// Local audio only; a missing file just plays nothing.
/// </summary>
public static class CharacterSelectMusic
{
    private static string Track(string name) => Path.Join(MainFile.ResPath, "audio", "char_select", $"{name}.mp3");

    private static string? TrackOf(CharacterModel? character) => character switch
    {
        Character.ShionTheBruiser => Track("shion"),
        SeelsTheReckless => Track("seels"),
        FryTheCommander => Track("fry"),
        SlalTheEndless => Track("slal"),
        _ => null,
    };

    private static AudioStreamPlayer? _player;
    private static string? _current;

    /// <summary>The theme of the selected character, if it's one of ours: what plays once nothing is hovered.</summary>
    private static string? _selected;

    private static bool IsPlaying => _player != null && GodotObject.IsInstanceValid(_player) && _player.Playing;

    private static void Play(string? path)
    {
        if (path == null || !ResourceLoader.Exists(path))
        {
            Stop();
            return;
        }
        if (_current == path && IsPlaying) return;
        StopPlayer();
        var sound = new ModSound(path, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = true;
        _player = ModAudio.PlaySoundGlobal(sound);
        _current = _player == null ? null : path;
        if (_player != null) NAudioManager.Instance?.SetBgmVol(0f);
    }

    private static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        NAudioManager.Instance?.SetBgmVol(SaveManager.Instance.SettingsSave.VolumeBgm);
    }

    private static void StopPlayer()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player))
        {
            _player.Stop();
            _player.GetParent()?.RemoveChild(_player);
            _player.QueueFree();
        }
        _player = null;
        _current = null;
    }

    private static bool IsSelected(NCharacterSelectButton button) =>
        Traverse.Create(button).Field<bool>("_isSelected").Value;

    [HarmonyPatch(typeof(NCharacterSelectButton), "OnFocus")]
    public static class FocusPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectButton __instance)
        {
            if (!__instance.IsLocked && TrackOf(__instance.Character) is { } track) Play(track);
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectButton), "OnUnfocus")]
    public static class UnfocusPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectButton __instance)
        {
            if (TrackOf(__instance.Character) is { } track && track == _current && !IsSelected(__instance)) Play(_selected);
        }
    }

    /// <summary>Picking one of ours plays (or keeps) their theme; picking anyone else stops it.</summary>
    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    public static class SelectPatch
    {
        [HarmonyPostfix]
        // Only the button: beta's SelectCharacter dropped the CharacterModel parameter
        public static void Postfix(NCharacterSelectButton charSelectButton)
        {
            _selected = charSelectButton.IsLocked ? null : TrackOf(charSelectButton.Character);
            Play(_selected);
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuClosed))]
    public static class ClosePatch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            _selected = null;
            Stop();
        }
    }

    /// <summary>The run's own music takes over (the game stops the menu music right before).</summary>
    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.BeginRun))]
    public static class BeginRunPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            _selected = null;
            Stop();
        }
    }
}
