using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Encounters;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Monsters;

/// <summary>
/// Abby, reverted to a Shadow Pokémon (Shadow Resurgence's fight, <see cref="ShadowAbbyEncounter"/>).
/// Abby's visuals with a purple Super Form-like aura. Infinite HP (<see cref="ShadowResurgencePower"/>), Super Luck.
/// Three turns, like the Battleworn Dummy, but she attacks (damage by act):
/// Turn 1: 2/4/5 x4. Turn 2: 4/6/8 x2. Turn 3: 13/15/17.
/// After her third attack her aura fades, she walks up to the nearest player creature and hops, and she leaves (the fight is won:
/// "Rescued!" on the rewards screen, <see cref="ShadowAbbyEncounter.Rescued"/>).
/// </summary>
public class ShadowAbby : CustomMonsterModel
{
    private const int InfiniteHp = 9999;
    private const int Turns = 3;

    public const string FirstMoveId = "FLURRY_MOVE";
    public const string SecondMoveId = "SLASH_MOVE";
    public const string LastMoveId = "RAZOR_WIND_MOVE";

    // [act 1, act 2, act 3]
    private static readonly int[] FirstDamage = [2, 4, 5];
    private const int FirstHits = 4;
    private static readonly int[] SecondDamage = [4, 6, 8];
    private const int SecondHits = 2;
    private static readonly int[] LastDamage = [13, 15, 17];

    private static string CrySfx => Path.Join(MainFile.ResPath, "audio", "monsters", "abby_cry.mp3");

    public override int MinInitialHp => InfiniteHp;
    public override int MaxInitialHp => InfiniteHp;

    public override bool ShouldDisappearFromDoom => false;

    /// <summary>0 to 2. Acts past the third (Act 4) use the third act's numbers.</summary>
    private int ActIndex => Math.Clamp(CombatState.RunState?.CurrentActIndex ?? 0, 0, FirstDamage.Length - 1);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        // The game also builds this on the template monster (asset preloading), before Creature is set:
        // the act is only read lazily, once she's in combat.
        var first = new MoveState(FirstMoveId, targets => Attack(FirstDamage[ActIndex], FirstHits),
            new LazyMultiAttackIntent(() => FirstDamage[ActIndex], FirstHits));
        var second = new MoveState(SecondMoveId, targets => Attack(SecondDamage[ActIndex], SecondHits),
            new LazyMultiAttackIntent(() => SecondDamage[ActIndex], SecondHits));
        var last = new MoveState(LastMoveId, LastMove, new SingleAttackIntent(() => LastDamage[ActIndex]));
        first.FollowUpState = second;
        second.FollowUpState = last;
        last.FollowUpState = last;
        return new MonsterMoveStateMachine([first, second, last], first);
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<ShadowResurgencePower>(context, Creature, Turns, Creature, null);
        await PowerCmd.Apply<SuperLuckPower>(context, Creature, 1, Creature, null);
    }

    public override Task BeforeCombatStart()
    {
        ShadowAbbyVisuals.Shadow(Creature);
        return Task.CompletedTask;
    }

    private async Task Attack(int damage, int hits)
    {
        // Not the attack's own sound: that one plays again on every hit
        SfxCmd.Play(CrySfx);
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.3f)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
    }

    private async Task LastMove(IReadOnlyList<Creature> targets)
    {
        await Attack(LastDamage[ActIndex], 1);
        if (Creature.IsDead || CombatState.Players.All(p => p.Creature.IsDead)) return;
        await Rescue();
    }

    /// <summary>She's herself again: the aura fades, she walks up to the nearest player creature and hops, then the fight is won (the rewards screen reads "Rescued!", Patches/RescuedRewardsHeaderPatch.cs).</summary>
    private async Task Rescue()
    {
        if (CombatState.Encounter is ShadowAbbyEncounter encounter) encounter.Rescued = true;

        ShadowAbbyVisuals.Rescued(Creature);
        await Cmd.Wait(1.6f);

        await CreatureCmd.Escape(Creature);
        await CombatManager.Instance.CheckWinCondition();
    }

    /// <summary>MultiAttackIntent whose per-hit damage is read when shown, not when built.</summary>
    private sealed class LazyMultiAttackIntent : MultiAttackIntent
    {
        public LazyMultiAttackIntent(Func<decimal> damage, int repeat) : base(0, repeat) => DamageCalc = damage;
    }

    public override NCreatureVisuals? CreateCustomVisuals()
    {
        var visuals = AbbyVisuals.Create();
        if (visuals == null || AbbyVisuals.Sprite(visuals) is not { } sprite) return visuals;
        // Abby's sprite faces right (she's normally a pet): as an enemy she faces the players, centered on her spot,
        // and lunges towards them (left)
        sprite.FlipH = true;
        AbbyVisuals.RemapX(sprite, x => AbbyVisuals.ShadowRestX + AbbyVisuals.RestX - x);
        AbbyVisuals.StandOnGround(visuals, sprite);
        return visuals;
    }
}
