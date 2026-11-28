using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Mismatched Magic (Team-Up), Fry's half (the Seels half is <see cref="MismatchedMagic"/>):
/// whenever your Partner Blood Bends, convert 3 Stars into Argue 10 (times Amount, as Stars allow).
/// Shares Mismatched Magic's icon.
/// </summary>
public class MismatchedMagicPartner : TeamUpPower, ISeelsListener
{
    public override string CustomPackedIconPath => "mismatched_magic.png".PowerImagePath();
    public override string CustomBigIconPath => "mismatched_magic.png".BigPowerImagePath();

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Blood", MismatchedMagic.BloodConverted),
        new DynamicVar("Heal", MismatchedMagic.HealPerConversion),
        new DynamicVar("Stars", MismatchedMagic.StarsConverted),
        new DynamicVar("Argue", MismatchedMagic.ArguePerConversion),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Blood>(),
        HoverTipFactory.FromKeyword(FryCardKeywords.Argue),
    ];

    public async Task AfterBloodBend(PlayerChoiceContext choiceContext, Player player, int x, CardModel? source)
    {
        if (Owner.IsDead || Owner.Player is not { } owner || !LivingPartners.Contains(player.Creature)) return;

        var conversions = Math.Min((int)Amount, owner.PlayerCombatState!.Stars / MismatchedMagic.StarsConverted);
        if (conversions <= 0) return;

        Flash();
        await PlayerCmd.LoseStars(MismatchedMagic.StarsConverted * conversions, owner);
        await FryMechanicsHelper.Argue(choiceContext, Owner, MismatchedMagic.ArguePerConversion * conversions, null);
    }
}
