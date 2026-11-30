using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Relics;

/// <summary>
/// Base class for the Chaos Emerald relics, only obtainable through the Special Stage quest (and Act 4).
/// EventRelicPool never feeds random relic drops, so these can't be found anywhere else.
/// Since 2026-11-30:
/// <list type="bullet">
/// <item>At the start of each combat, applies its passive (<see cref="EmeraldPassive"/>). It costs nothing and stays on
/// until its Burst is played that fight.</item>
/// <item>Outside the Act 4 Architect fight, its Emerald Power card is shuffled into the Draw Pile at the start of each
/// fight. In the Architect fight it's picked from the Emerald wheel instead (<see cref="EmeraldWheel"/>), once per fight;
/// once used, the relic greys out.</item>
/// <item>In the Act 4 Architect fight, its tooltip says whether he stole it, you got it back, or its energy is spent.</item>
/// </list>
/// Act 4 is unlocked by <see cref="ChaosTelephone"/> instead.
/// </summary>
[Pool(typeof(EventRelicPool))]
public abstract class ChaosEmeraldRelic : ShionTheBruiserRelic
{
    private const string StolenKey = "Stolen";
    private const string BackKey = "Back";
    private const string SpentKey = "Spent";

    public abstract ChaosEmeraldColor Color { get; }

    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath =>
        $"emeralds/emerald_solo_{ChaosEmeraldHelper.ColorKey(Color)}.png".RelicImagePath();

    protected override string PackedIconOutlinePath => "emeralds/emerald_solo_white.png".RelicImagePath();

    protected override string BigIconPath => PackedIconPath;

    // Shown in the description (state of this emerald in the current fight, kept up to date by RefreshFightState)
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar(StolenKey, 0),
        new DynamicVar(BackKey, 0),
        new DynamicVar(SpentKey, 0),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard(ChaosEmeraldHelper.EmeraldPowerCard(Color)),
        HoverTipFactory.FromKeyword(DreamersKeywords.EmeraldPower),
    ];

    // ── This fight's state (only changed by hooks and synced actions: the same on every client) ──

    /// <summary>Its Emerald Power was already picked from the Emerald wheel this fight.</summary>
    public bool UsedThisCombat { get; private set; }

    public void MarkUsed()
    {
        AssertMutable();
        UsedThisCombat = true;
        Flash();
        RefreshFightState();
    }

    /// <summary>Updates the greyed-out icon and the Architect-fight lines of the tooltip.</summary>
    public void RefreshFightState()
    {
        if (!IsMutable) return;
        var inCombat = Owner.Creature.CombatState != null;
        var inArchitectFight = inCombat && StrifeArchitect.InArchitectFight(Owner);
        var seized = inCombat && StrifeArchitect.IsSeized(Owner, Color);
        var used = inCombat && UsedThisCombat;

        DynamicVars[StolenKey].BaseValue = seized ? 1 : 0;
        DynamicVars[BackKey].BaseValue = inArchitectFight && !seized && !used ? 1 : 0;
        DynamicVars[SpentKey].BaseValue = used ? 1 : 0;
        Status = used ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    public override async Task BeforeCombatStart()
    {
        UsedThisCombat = false;
        RefreshFightState();
        await EmeraldPassive.Apply(new ThrowingPlayerChoiceContext(), Owner.Creature, Color);

        // The Architect fight: picked from the Emerald wheel instead
        if (StrifeArchitect.InArchitectFight(Owner)) return;

        var card = Owner.Creature.CombatState?.CreateCard(ChaosEmeraldHelper.EmeraldPowerCard(Color), Owner);
        if (card is null) return;

        CardCmd.PreviewCardPileAdd(
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, Owner, CardPilePosition.Random)
        );
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        UsedThisCombat = false;
        // Out of combat: back to normal (no "stolen"/"used" lines)
        DynamicVars[StolenKey].BaseValue = 0;
        DynamicVars[BackKey].BaseValue = 0;
        DynamicVars[SpentKey].BaseValue = 0;
        Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }

    /// <summary>Updates every emerald relic of every player in that fight (Architect events).</summary>
    public static void RefreshAll(IEnumerable<MegaCrit.Sts2.Core.Entities.Players.Player> players)
    {
        foreach (var player in players)
        {
            foreach (var relic in player.Relics.OfType<ChaosEmeraldRelic>()) relic.RefreshFightState();
        }
    }
}
