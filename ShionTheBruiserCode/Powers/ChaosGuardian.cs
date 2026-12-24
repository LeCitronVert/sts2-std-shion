using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Powers;

/// <summary>
/// Chaos Guardian (Team-Up), on Slal: your Partner's Osty has X more Max HP until you take unblocked attack damage.
/// Losing it never kills Osty. A revived Osty gets its Max HP from its new Summon, so its bonus is already gone by then.
/// </summary>
public class ChaosGuardian : TeamUpPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private Dictionary<Creature, int> _bonuses = [];

    // MemberwiseClone shares the dictionary with the canonical model, so give each instance its own.
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _bonuses = [];
    }

    public async Task Protect(Creature osty, int maxHp)
    {
        _bonuses[osty] = _bonuses.GetValueOrDefault(osty) + maxHp;
        await CreatureCmd.GainMaxHp(osty, maxHp);
        Sts2Compat.RescaleOsty(osty);
    }

    public override Task AfterOstyRevived(Creature osty)
    {
        _bonuses.Remove(osty);
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return;

        Flash();
        var bonuses = _bonuses.ToList();
        _bonuses.Clear();
        foreach (var (osty, bonus) in bonuses)
        {
            if (osty.IsDead) continue;

            var maxHp = Math.Max(osty.MaxHp - bonus, 1);
            if (osty.CurrentHp > maxHp) await CreatureCmd.SetCurrentHp(osty, maxHp);
            await CreatureCmd.SetMaxHp(osty, maxHp);
            Sts2Compat.RescaleOsty(osty);
        }
        await PowerCmd.Remove(this);
    }
}
