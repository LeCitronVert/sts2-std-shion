using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Encounters;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Monsters;

/// <summary>
/// Trixie, "The Procuror" (the Author Trial's fight, <see cref="ProcurorEncounter"/>). Scenery: untargetable, no
/// health bar, doesn't act and doesn't keep the fight going (<see cref="ProcurorStagePower"/>); the Whimsical Hats she
/// summons do the fighting. She runs the show:
/// - Start of combat: every player gets Auto-correct.
/// - End of each enemy turn: a player with Temporary Damage X and X or less HP is Stunned. If every living player is
///   Stunned, the fight ends: "Cornered…", every enemy leaves, no rewards.
/// - A player dies: "[Player] completely ruined The Procuror's performance."
/// Poses (Visuals/ProcurorVisuals.cs): Cast at the start (summon + Auto-correct), when a hat Confuses and when she
/// Stuns someone; Attack when a hat Flaps; Defeat (turns and runs) when the fight is won.
/// Lines: monsters.json, "SHIONTHEBRUISER-TRIXIE.*".
/// </summary>
public class Trixie : CustomMonsterModel
{
    private const int InfiniteHp = 9999;
    private static string SpritePath => "monsters/trixie.png".ImagePath();
    private string LocPrefix => Id.Entry;

    public override int MinInitialHp => InfiniteHp;
    public override int MaxInitialHp => InfiniteHp;

#if STS2_BETA
    public override bool IsInteractable => false;
#else
    public override bool IsHealthBarVisible => false;
#endif

    public override bool ShouldDisappearFromDoom => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var idle = new MoveState("NOTHING_MOVE", _ => Task.CompletedTask);
        idle.FollowUpState = idle;
        return new MonsterMoveStateMachine([idle], idle);
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<ProcurorStagePower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        ProcurorVisuals.TrixieIdle(Creature);
    }

    public override async Task BeforeCombatStart()
    {
        ProcurorVisuals.TrixieIdle(Creature); // in case her node wasn't there yet when she was added
        ProcurorVisuals.TrixieCast(Creature); // she summons her hats and curses the players
        if (CombatState == null) return;
        foreach (var player in CombatState.Players)
        {
            if (player.Creature.IsDead) continue;
            await PowerCmd.Apply<AutoCorrectPower>(new ThrowingPlayerChoiceContext(), player.Creature, 1, Creature, null);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || CombatState == null || Creature.IsDead) return;

        var living = CombatState.Players.Where(p => p.Creature.IsAlive).Select(p => p.Creature).ToList();
        if (living.Count == 0) return;

        foreach (var player in living)
        {
            if (player.HasPower<ProcurorStunPower>()) continue;
            if (player.GetPower<TemporaryDamagePower>() is { } temporary && player.CurrentHp <= temporary.Amount)
            {
                ProcurorVisuals.TrixieCast(Creature);
                await PowerCmd.Apply<ProcurorStunPower>(choiceContext, player, 1, Creature, null);
            }
        }

        if (living.All(p => p.HasPower<ProcurorStunPower>()))
        {
            await Cornered();
        }
    }

    /// <summary>Everyone's Stunned: the show's over. Every enemy leaves, and the encounter gives no rewards.</summary>
    private async Task Cornered()
    {
        if (CombatState?.Encounter is ProcurorEncounter encounter) encounter.Cornered = true;

        ProcurorVisuals.Message(new LocString("monsters", $"{LocPrefix}.CORNERED").GetFormattedText());
        ProcurorVisuals.TrixieWin(Creature);
        await Cmd.Wait(1.2f);

        foreach (var enemy in CombatState!.Enemies.Where(e => e != Creature && e.IsAlive).ToList())
        {
            ProcurorVisuals.Leave(enemy);
        }
        ProcurorVisuals.Leave(Creature);
        await Cmd.Wait(0.6f);

        foreach (var enemy in CombatState.Enemies.Where(e => e != Creature && e.IsAlive).ToList())
        {
            await CreatureCmd.Escape(enemy);
        }
        await CreatureCmd.Escape(Creature);
        await CombatManager.Instance.CheckWinCondition();
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature.Player is not { } player || Creature.IsDead) return Task.CompletedTask;

        var line = new LocString("monsters", $"{LocPrefix}.RUINED");
        line.Add(new StringVar("Player", SlalMechanicsHelper.GetPlayerName(player)));
        ProcurorVisuals.Message(line.GetFormattedText());
        return Task.CompletedTask;
    }

    /// <summary>
    /// Beaten: when her last hat falls, the game kills her (all that's left are secondary enemies) and removes her
    /// node. She turns tail and runs instead of fading out. Visual only.
    /// </summary>
    public override Task BeforeDeath(Creature creature)
    {
        if (creature == Creature && CombatState?.Encounter is ProcurorEncounter { Cornered: false })
        {
            ProcurorVisuals.TrixieDefeat(Creature);
        }
        return Task.CompletedTask;
    }

    /// <summary>The living Trixie of this combat, if any (for her poses when her hats act).</summary>
    public static Creature? Find(ICombatState? combatState) =>
        combatState?.Enemies.FirstOrDefault(e => e.Monster is Trixie && e.IsAlive);

    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromResource(SpritePath);
}
