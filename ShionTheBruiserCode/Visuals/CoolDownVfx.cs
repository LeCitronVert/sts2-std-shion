using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Afflictions;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// Cool Down: Globe Head's Galvanized overlay flashes in icy blue on each affected card, with one Frost orb sound.
/// Purely visual, and only for the player whose Hand it is.
/// </summary>
public static class CoolDownVfx
{
    private const float FadeIn = 0.08f;
    private const float FadeOut = 0.35f;
    private const string Sound = "frost_orb_passive.mp3"; // FrostOrb's own passive sound

    private static readonly Color Ice = new("8fe0ff");

    public static void Play(Player player, IReadOnlyList<CardModel> cards)
    {
        if (!LocalContext.IsMe(player)) return;

        NDebugAudioManager.Instance?.Play(Sound);
        foreach (var card in cards)
        {
            Flash(card);
        }
    }

    private static void Flash(CardModel card)
    {
        var galvanized = ModelDb.Affliction<Galvanized>();
        if (NCard.FindOnTable(card) is not { } node || !galvanized.HasOverlay) return;

        var overlay = galvanized.CreateOverlay();
        overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
        overlay.Modulate = Ice with { A = 0f };
        node.OverlayContainer.AddChildSafely(overlay);

        // Bound to the overlay: gone with it if the card leaves the Hand first
        var tween = overlay.CreateTween();
        tween.TweenProperty(overlay, "modulate:a", 1f, FadeIn);
        tween.TweenProperty(overlay, "modulate:a", 0f, FadeOut);
        tween.TweenCallback(Callable.From(overlay.QueueFree));
    }
}
