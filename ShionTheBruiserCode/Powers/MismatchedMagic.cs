using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Mismatched Magic (Team-Up), on Seels: at the end of your turn, if you Blood Bent and a Partner spent Stars this turn,
/// you and those Partners gain 2 Strength and ALL enemies lose 15 HP (times Amount).
/// Only counts what happens while the power is there.
/// </summary>
public class MismatchedMagic : TeamUpPower, ISeelsListener
{
    public const int StrengthGained = 2;
    public const int EnemyHpLoss = 15;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Strength", StrengthGained),
        new DynamicVar("HpLoss", EnemyHpLoss),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(SeelsCardKeywords.BloodBend),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    private bool _bloodBent;
    private List<Creature> _starSpenders = [];

    // MemberwiseClone shares the list with the canonical model, so give each instance its own.
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _starSpenders = [];
    }

    public Task AfterBloodBend(PlayerChoiceContext choiceContext, Player player, int x, CardModel? source)
    {
        if (player.Creature == Owner) _bloodBent = true;
        return Task.CompletedTask;
    }

    public override Task AfterStarsSpent(int amount, Player spender)
    {
        if (amount > 0 && Partners.Contains(spender.Creature) && !_starSpenders.Contains(spender.Creature))
        {
            _starSpenders.Add(spender.Creature);
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;

        var bloodBent = _bloodBent;
        var spenders = _starSpenders.ToList();
        _bloodBent = false;
        _starSpenders.Clear();
        if (!bloodBent || spenders.Count == 0 || Owner.IsDead || Owner.CombatState is not { } combatState) return;

        Flash();
        foreach (var creature in spenders.Where(p => p.IsAlive).Prepend(Owner))
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, creature, StrengthGained * Amount, Owner, null);
        }
        await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies.ToList(), EnemyHpLoss * Amount,
            ValueProp.Unblockable | ValueProp.Unpowered, Owner, null, null);
    }
}
