using BaseLib.Utils;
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
/// Since 2026-11-29 (emerald rework):
/// <list type="bullet">
/// <item>At the start of each combat, applies its passive (<see cref="EmeraldPassive"/>). Passives only apply while you
/// have a Ring, and spend one each time.</item>
/// <item>Its Emerald Power card is no longer added to the Draw Pile: it's picked from the Emerald wheel (shown in every
/// fight while you hold an emerald, <see cref="EmeraldWheel"/>), once per fight. Once used, the relic greys out.</item>
/// <item>Whenever you deal damage to an enemy in an Elite or Boss fight, gain 1 Ring per Chaos Emerald you hold.</item>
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
        HoverTipFactory.FromPower<Rings>(),
    ];

    // ── Counter: in a fight, shows the current Ring cost of this emerald's passive (while it's on) ──

    private bool _inCombat;

    private EmeraldPassive? Passive =>
        IsMutable && _inCombat && Owner.Creature.CombatState != null ? EmeraldPassive.Get(Owner.Creature, Color) : null;

    public override bool ShowCounter => Passive != null;

    public override int DisplayAmount => Passive?.RingCost ?? 0;

    /// <summary>Called by the passive when it's applied / removed and when its cost goes up.</summary>
    public void RefreshCounter() => InvokeDisplayAmountChanged();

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
        _inCombat = true;
        RefreshFightState();
        await EmeraldPassive.Apply(new ThrowingPlayerChoiceContext(), Owner.Creature, Color);
        RefreshCounter();
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        UsedThisCombat = false;
        // Out of combat: back to normal (no "stolen"/"used" lines)
        DynamicVars[StolenKey].BaseValue = 0;
        DynamicVars[BackKey].BaseValue = 0;
        DynamicVars[SpentKey].BaseValue = 0;
        Status = RelicStatus.Normal;
        _inCombat = false;
        RefreshCounter();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Elite / Boss fights: dealing damage to an enemy gives 1 Ring per held Chaos Emerald. Only the first emerald relic
    /// handles it (for all of them), so it's one Ring gain per hit.
    /// </summary>
    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        var creature = Owner.Creature;
        if (dealer == null || creature.IsDead || result.UnblockedDamage <= 0 || target.Side == creature.Side) return;
        if (dealer != creature && dealer.PetOwner?.Creature != creature) return;
        if (creature.CombatState?.Encounter?.RoomType is not (RoomType.Elite or RoomType.Boss)) return;
        if (Owner.Relics.OfType<ChaosEmeraldRelic>().FirstOrDefault() != this) return;

        var emeralds = Owner.Relics.OfType<ChaosEmeraldRelic>().Select(r => r.Color).Distinct().Count();
        if (emeralds <= 0) return;
        Flash();
        await Rings.Gain(choiceContext, creature, emeralds * StrifeConfig.RingsPerEmeraldOnEliteDamage);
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
