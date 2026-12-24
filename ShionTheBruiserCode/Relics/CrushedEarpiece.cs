using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Cards;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Chaos Lesson event, Fry. Requests grant you 1 Strength and 1 Star instead of their normal effect when they resolve
/// (<see cref="Requested.Advance"/>).
/// </summary>
[Pool(typeof(EventRelicPool))]
public class CrushedEarpiece : FryTheCommanderRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1m), new StarsVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    /// <summary>True when the Request's own effect shouldn't happen.</summary>
    public static async Task<bool> TryReplaceRequest(PlayerChoiceContext choiceContext, Creature owner)
    {
        if (owner.Player is not { } player || player.GetRelic<CrushedEarpiece>() is not { IsMelted: false } relic) return false;
        relic.Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, owner, relic.DynamicVars.Strength.BaseValue, owner, null);
        await PlayerCmd.GainStars(relic.DynamicVars.Stars.BaseValue, player);
        return true;
    }
}
