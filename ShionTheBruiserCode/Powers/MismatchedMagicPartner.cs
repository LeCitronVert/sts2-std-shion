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
/// No longer applied since 2026-12-24: <see cref="MismatchedMagic"/> does everything.
/// </summary>
public class MismatchedMagicPartner : TeamUpPower, ISeelsListener
{
    private const int BloodConverted = 1;
    private const int HealPerConversion = 2;
    private const int StarsConverted = 3;
    private const int ArguePerConversion = 10;

    public override string CustomPackedIconPath => "mismatched_magic.png".PowerImagePath();
    public override string CustomBigIconPath => "mismatched_magic.png".BigPowerImagePath();

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Blood", BloodConverted),
        new DynamicVar("Heal", HealPerConversion),
        new DynamicVar("Stars", StarsConverted),
        new DynamicVar("Argue", ArguePerConversion),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<Blood>(),
        HoverTipFactory.FromKeyword(FryCardKeywords.Argue),
    ];

    public async Task AfterBloodBend(PlayerChoiceContext choiceContext, Player player, int x, CardModel? source)
    {
        if (Owner.IsDead || Owner.Player is not { } owner || !LivingPartners.Contains(player.Creature)) return;

        var conversions = Math.Min((int)Amount, owner.PlayerCombatState!.Stars / StarsConverted);
        if (conversions <= 0) return;

        Flash();
        await PlayerCmd.LoseStars(StarsConverted * conversions, owner);
        await FryMechanicsHelper.Argue(choiceContext, Owner, ArguePerConversion * conversions, null);
    }
}
