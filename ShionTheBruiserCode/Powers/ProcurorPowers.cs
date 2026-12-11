using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

// The Procuror's fight (Trixie, the Author Trial): see Monsters/Trixie.cs and Events/AuthorTrial.cs.

/// <summary>
/// Whimsical Hats. "All attack damage inflicted is Temporary": attack damage that gets through Block costs no HP and
/// adds to the target's <see cref="TemporaryDamagePower"/> instead.
/// The would-be HP loss is read before Block is applied (amount - Block) and zeroed in the last HP-loss modifier, so the
/// Modify hook stays free of side effects. HP-loss reducers (Intangible, Tungsten Rod...) are not counted.
/// </summary>
public class WhimsicalPower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<TemporaryDamagePower>()];

    private class Data
    {
        public readonly Dictionary<Creature, decimal> pending = [];
    }

    protected override object InitInternalData() => new Data();

    private bool IsTemporary(Creature target, ValueProp props, Creature? dealer) =>
        dealer == Owner && target.Player != null && props.IsPoweredAttack();

    public override Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (IsTemporary(target, props, dealer))
        {
            GetInternalData<Data>().pending[target] = Math.Max(0m, amount - target.Block);
        }
        return Task.CompletedTask;
    }

#if STS2_BETA
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
        =>
        IsTemporary(target, props, dealer) ? 0m : amount;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (dealer != Owner || !GetInternalData<Data>().pending.Remove(target, out var temporary)) return;
        if (temporary <= 0m || target.IsDead) return;
        await PowerCmd.Apply<TemporaryDamagePower>(choiceContext, target, temporary, Owner, null);
    }
}

/// <summary>
/// Players, in the Procuror's fight. The Temporary Damage taken this combat (X). At the end of the enemy turn, a player
/// with X or less HP is Stunned (<see cref="ProcurorStunPower"/>); the check is done by <see cref="Trixie"/>.
/// </summary>
public class TemporaryDamagePower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ProcurorStunPower>()];
}

/// <summary>
/// "Stunned" by the Procuror: you can't play cards and your turns end on their own. Lasts until the end of combat.
/// When every living player is Stunned, the fight ends (<see cref="Trixie"/>).
/// </summary>
public class ProcurorStunPower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card.Owner != Owner.Player;

    public override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (player == Owner.Player && Owner.IsAlive)
        {
            PlayerCmd.EndTurn(player, canBackOut: false);
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Players, in the Procuror's fight. "The first card you play each turn has no effect. It returns to your Hand and
/// increases its cost by 1 energy this turn." Done like Burlesque Wind-Up: the play count goes to 0, so the card
/// resolves nothing, and its result pile becomes the Hand. Any first play counts, autoplays included.
/// </summary>
public class AutoCorrectPower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    private class Data
    {
        public bool triggeredThisTurn;
    }

    protected override object InitInternalData() => new Data();

    private bool Corrects(CardModel card) => !GetInternalData<Data>().triggeredThisTurn && card.Owner == Owner.Player;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner)) GetInternalData<Data>().triggeredThisTurn = false;
        return Task.CompletedTask;
    }

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location) =>
        Corrects(card) ? location with { pileType = PileType.Hand, position = CardPilePosition.Bottom } : location;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        Corrects(card) ? 0 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (!Corrects(card)) return Task.CompletedTask;
        GetInternalData<Data>().triggeredThisTurn = true;
        card.EnergyCost.AddThisTurn(1);
        Flash();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Whimsical Hats: the Thieving Hopper's Flutter, for the hats (the base power only works on the Hopper).
/// Takes 50% less damage from attacks; loses 1 each time attack damage gets through. At 0, the hat is grounded:
/// Stunned for its next move (<see cref="WhimsicalHatMonster.Ground"/>), then it lifts off with Flutter again.
/// </summary>
public class HatFlutterPower : ShionTheBruiserPower
{
    private const string DamageDecreaseKey = "DamageDecrease";

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(DamageDecreaseKey, 50m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !props.IsPoweredAttack()) return 1m;
        return DynamicVars[DamageDecreaseKey].BaseValue / 100m;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage == 0 || !props.IsPoweredAttack()) return;
        await PowerCmd.Decrement(this);
        if (Amount <= 0 && Owner.IsAlive && Owner.Monster is WhimsicalHatMonster hat)
        {
            Flash();
            await hat.Ground();
        }
    }
}

/// <summary>
/// Whimsical Hats, like the Axebot's Stock: "When killed, a new weaker Whimsical Hat is summoned in its place."
/// The new hat has this minus 1 Stack and 2 less Strength, and keeps the intent the dead one showed.
/// </summary>
public class StackPower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature target,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || target != Owner || Amount <= 0 || Owner.Monster is not WhimsicalHatMonster dead || CombatState == null) return;

        var hat = (WhimsicalHatMonster)ModelDb.Monster<WhimsicalHatMonster>().ToMutable();
        hat.StackAmount = Amount - 1;
        hat.StrengthOffset = dead.StrengthOffset - WhimsicalHatMonster.StrengthLossPerStack;
        hat.StartsWithConfuse = dead.NextMove.StateId == WhimsicalHatMonster.ConfuseMoveId;

        var creature = await CreatureCmd.Add(hat, CombatState, Owner.Side, Owner.SlotName);
        creature.SetNodeVisible(false);
        _ = TaskHelper.RunSafely(RevealAfterDeathAnim(creature, deathAnimLength));
    }

    private static async Task RevealAfterDeathAnim(Creature creature, float deathAnimLength)
    {
        await Cmd.CustomScaledWait(deathAnimLength, deathAnimLength);
        creature.SetNodeVisible(true);
        ProcurorVisuals.PopIn(creature);
    }

    public override bool ShouldStopCombatFromEnding() => true;
}

/// <summary>
/// Hidden, on Trixie: she's scenery, so she doesn't keep the fight going (a secondary enemy, like minions).
/// </summary>
public class ProcurorStagePower : ShionTheBruiserPower
{
    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override bool IsVisibleInternal => false;
    public override bool OwnerIsSecondaryEnemy => true;
}
