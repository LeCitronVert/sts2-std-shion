using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Strife;
using ShionTheBruiser.ShionTheBruiserCode.Timeline.BaseLibEpochs;

namespace ShionTheBruiser.ShionTheBruiserCode.Timeline;

// The Dreamers' shared story, from the "Slay the Dreamers - Al notes - Dreamers - Epochs" sheet.
// Its slot opens with Shion's "The Call" (ShionTheCallEpoch.GetTimelineExpansion): the Chaos Emeralds it needs
// only exist once the Dreamers are around.

public sealed class DreamersStory : CustomStoryModel
{
    public override EpochModel[] Epochs =>
    [
        EpochModel.Get<WarmEmbraceEpoch>(),
        EpochModel.Get<DreamersTodo1Epoch>(),
    ];
}

/// <summary>
/// 1. "Warm Embrace" Unlock two Chaos Emeralds (in the save file). Column of Seels' "Condensed Might".
/// Unlocks Cosmo, who sometimes welcomes the party instead of Neow (Ancients/CosmoSpawn.cs).
/// </summary>
public class WarmEmbraceEpoch : DreamersEpoch<DreamersStory>
{
    public const int EmeraldsNeeded = 2;

    public override EpochEra Era => EpochEra.Invitation7;
    public override int EraPosition => 5;

    // Checked after ChaosEmeraldUnlockPatch has saved this run's Emeralds
    public override bool IsEarnedPostRun(SerializablePlayer player, SerializableRun run, bool victory) =>
        ChaosEmeraldHelper.UnlockedColors.Count >= EmeraldsNeeded;
}

/// <summary>
/// 2. "TODO" (placeholder title, text and art, 2026-11-30): beat the Act 4 Architect (win a run that went through
/// <see cref="StrifeAct"/>: its only victory room comes after him). Column of Warm Embrace, one row up.
/// Lets you Seek several Chaos Emeralds in one run (<see cref="ChaosEmeraldHelper.CanSeekMultiple"/>): without it, Seek
/// is once per run and only for your own character's Emerald.
/// </summary>
public class DreamersTodo1Epoch : DreamersEpoch<DreamersStory>
{
    public override EpochEra Era => EpochEra.Invitation7;
    public override int EraPosition => 6;

    public override bool IsEarnedPostRun(SerializablePlayer player, SerializableRun run, bool victory) =>
        victory && run.Acts.Any(a => a.Id == ModelDb.Act<StrifeAct>().Id);
}
