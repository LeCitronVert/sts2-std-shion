using BaseLib.Abstracts;
using BaseLib.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

public class CriticalDraw : CustomTemporaryPowerModelWrapper<CriticalDrawPower, CriticalDrawPower>
{
    public override string CustomPackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();
    public override string CustomBigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();

    // The inner CriticalDrawPower already reads "this turn" and looks identical, so hide the temp holder.
    // Expiry runs through hooks, not the UI, so it still removes CriticalDrawPower at end of turn.
    protected override bool IsVisibleInternal => false;
}