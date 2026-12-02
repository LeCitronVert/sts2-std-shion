using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.RestSiteOptions;

/// <summary>
/// Chaos Emerald sidequest, step 1. Since 2026-11-30, two modes (see <see cref="ChaosEmeraldHelper.CanSeek"/>):
/// <list type="bullet">
/// <item>Default: once per run, adds an Emerald Challenge for your own character's Emerald (no wheel, legacy mask 0).</item>
/// <item>If your character beat the Act 4 Architect before (<see cref="ChaosEmeraldHelper.CanSeekMultiple"/>): at every rest site, opens the Seek
/// wheel (<see cref="SeekWheelUi"/>): pick one or more Emeralds you don't have, confirm with the green checkmark, and get
/// ONE Emerald Challenge card holding all of their challenges (and Emeralds). Closing the wheel cancels.</item>
/// </list>
/// </summary>
public class Seek(Player owner) : CustomRestSiteOption(owner)
{
    public override string OptionId => "SeekChaosEmerald";

    public override string? CustomIconPath => Path.Join(MainFile.ResPath, "images", "ui", "rest", "seek.png");

    /// <summary>Bit set in the synced choice when the owner has all seven Emeralds unlocked in their save.</summary>
    private const int AllUnlockedBit = 1 << 7;

    public override LocString Description => ChaosEmeraldHelper.CanSeekMultiple(Owner)
        ? new LocString("rest_site_ui", $"OPTION_{OptionId}.descriptionMultiple")
        : base.Description;

    public override async Task<bool> OnSelect()
    {
        var multiple = ChaosEmeraldHelper.CanSeekMultiple(Owner);
        var choice = await SyncChoice(multiple);
        if (!multiple)
        {
            // Own character's Emerald (mask 0); only the "all unlocked" bit matters
            var own = Owner.RunState.CreateCard<SpecialStage>(Owner);
            own.GrantsCombo = (choice & AllUnlockedBit) != 0;
            ChaosEmeraldHelper.HasSought.Set(Owner, true);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(own, PileType.Deck));
            return true;
        }

        var mask = choice & (AllUnlockedBit - 1);
        // Only Emeralds that can still be sought (checked again: the same on every client)
        var colors = SpecialStage.ColorsOf(mask).Intersect(ChaosEmeraldHelper.SeekableColors(Owner)).ToList();
        if (colors.Count == 0) return false;

        var card = Owner.RunState.CreateCard<SpecialStage>(Owner);
        card.EmeraldMask = SpecialStage.MaskOf(colors);
        card.GrantsCombo = (choice & AllUnlockedBit) != 0;
        ChaosEmeraldHelper.HasSought.Set(Owner, true);

        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck));
        return true;
    }

    /// <summary>
    /// The owner's client opens the wheel (<paramref name="multiple"/> only) and broadcasts the picked Emeralds (bits 0-6,
    /// 0 = cancelled) and whether all seven are unlocked in their local save (bit 7); every other client waits for that
    /// answer (like card choices).
    /// </summary>
    private async Task<int> SyncChoice(bool multiple)
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        var choiceId = synchronizer.ReserveChoiceId(Owner);
        var choiceContext = new BlockingPlayerChoiceContext();
        await choiceContext.SignalPlayerChoiceBegun(Owner, PlayerChoiceOptions.None);

        int choice;
        if (LocalContext.IsMe(Owner) && RunManager.Instance.NetService.Type != NetGameType.Replay)
        {
            var mask = multiple ? await SeekWheelUi.Pick(Owner) : 0;
            choice = mask | ((mask != 0 || !multiple) && ChaosEmeraldHelper.AllUnlocked() ? AllUnlockedBit : 0);
            synchronizer.SyncLocalChoice(Owner, choiceId, PlayerChoiceResult.FromIndex(choice));
        }
        else
        {
            choice = (await synchronizer.WaitForRemoteChoice(Owner, choiceId)).AsIndex();
        }

        await choiceContext.SignalPlayerChoiceEnded();
        return choice;
    }
}

/// <summary>
/// The Seek wheel: the Emerald wheel scene (scenes/fx/emerald_wheel.tscn) as a multi-pick. Each section is a Chaos
/// Emerald (greyed out if you hold it or an Emerald Challenge in your deck already promises it); picking one toggles it
/// (green). The top section, a green checkmark where Super Form usually is, confirms. Closing it cancels. Local only:
/// the result is synced by <see cref="Seek"/>.
/// </summary>
public static class SeekWheelUi
{
    private static readonly string ScenePath = Path.Join(MainFile.ResPath, "scenes", "fx", "emerald_wheel.tscn");
    private const float WheelOuterRadius = 290f;

    /// <summary>Sections clockwise from the top: the checkmark, then the Emeralds in the Emerald wheel's order.</summary>
    private static readonly IReadOnlyList<ChaosEmeraldColor?> Sections = EmeraldWheel.Sections;

    /// <summary>Returns the picked Emeralds as a mask (bit = color value), 0 if cancelled.</summary>
    public static Task<int> Pick(Player player)
    {
        var done = new TaskCompletionSource<int>();
        if (!ResourceLoader.Exists(ScenePath) || NRun.Instance?.GlobalUi is not { } globalUi)
        {
            done.SetResult(0);
            return done.Task;
        }

        var seekable = ChaosEmeraldHelper.SeekableColors(player);
        var selected = new HashSet<ChaosEmeraldColor>();
        var wheel = GD.Load<PackedScene>(ScenePath).Instantiate<Control>();
        globalUi.AddChild(wheel);
        wheel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        void Fill()
        {
            var textures = new Godot.Collections.Array();
            var selectable = new Godot.Collections.Array();
            var picked = new Godot.Collections.Array();
            foreach (var section in Sections)
            {
                if (section is { } color)
                {
                    var path = $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(color)}.png".RelicImagePath();
                    textures.Add(ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null);
                    selectable.Add(seekable.Contains(color));
                    picked.Add(selected.Contains(color));
                }
                else
                {
                    // The confirm checkmark (drawn by the wheel)
                    textures.Add(default(Variant));
                    selectable.Add(selected.Count > 0);
                    picked.Add(false);
                }
            }
            wheel.Call("setup", textures, selectable, picked, Sections.ToList().IndexOf(null));
        }

        void Finish(int mask)
        {
            if (done.Task.IsCompleted) return;
            if (GodotObject.IsInstanceValid(wheel))
            {
                NHoverTipSet.Remove(wheel);
                wheel.QueueFree();
            }
            done.SetResult(mask);
        }

        void ShowTip(int index)
        {
            if (!GodotObject.IsInstanceValid(wheel)) return;
            NHoverTipSet.Remove(wheel);
            if (index < 0 || index >= Sections.Count) return;

            var tips = new List<IHoverTip>();
            if (Sections[index] is { } color)
            {
                tips.AddRange(HoverTipFactory.FromRelic(ChaosEmeraldHelper.SoloRelic(color)));
                tips.AddRange(SpecialStage.ChallengeHoverTips(color));
                if (!seekable.Contains(color))
                {
                    var held = ChaosEmeraldHelper.HeldColors(player).Contains(color);
                    tips.Insert(0, new HoverTip(new LocString("static_hover_tips",
                        held ? "SHIONTHEBRUISER-SEEK_WHEEL_HELD.description" : "SHIONTHEBRUISER-SEEK_WHEEL_PENDING.description")));
                }
            }
            else
            {
                tips.Add(new HoverTip(new LocString("static_hover_tips", "SHIONTHEBRUISER-SEEK_WHEEL_CONFIRM.title"),
                    new LocString("static_hover_tips", "SHIONTHEBRUISER-SEEK_WHEEL_CONFIRM.description")));
            }
            var center = wheel.GetGlobalRect().GetCenter();
            NHoverTipSet.CreateAndShow(wheel, tips)?.SetGlobalPosition(center + new Vector2(WheelOuterRadius + 30f, -200f));
        }

        wheel.Connect("hovered", Callable.From<int>(ShowTip));
        wheel.Connect("chosen", Callable.From<int>(index =>
        {
            if (done.Task.IsCompleted || index < 0 || index >= Sections.Count) return;
            if (Sections[index] is { } color)
            {
                if (!selected.Remove(color)) selected.Add(color);
                Fill();
                return;
            }
            if (selected.Count > 0) Finish(SpecialStage.MaskOf(selected));
        }));
        wheel.Connect("closed", Callable.From(() => Finish(0)));
        Fill();
        return done.Task;
    }
}
