using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Monsters;

/// <summary>
/// The Procuror's summons (<see cref="Trixie"/>). 30-35 HP, Whimsical, Flutter 3, Stack 4.
/// Alternates Confuse (a Daze on top of your Draw Pile and one in your Discard Pile) and Flap (8x2).
/// Replacement hats from Stack come with 1 less Stack, 2 less Strength, and the intent the dead hat showed.
/// </summary>
public class WhimsicalHatMonster : CustomMonsterModel
{
    public const string ConfuseMoveId = "CONFUSE_MOVE";
    public const string FlapMoveId = "FLAP_MOVE";

    private const int FlapDamage = 8;
    private const int FlapHits = 2;
    private const int FlutterAmount = 3;
    private const int InitialStack = 4;
    public const int StrengthLossPerStack = 2;

    private static string SpritePath => "monsters/whimsical_hat.png".ImagePath();

    public override int MinInitialHp => 30;
    public override int MaxInitialHp => 35;

    private bool _startsWithConfuse;
    private int _stackAmount = InitialStack;
    private int _strengthOffset;

    /// <summary>Set before it's added: Confuse first, else Flap first.</summary>
    public bool StartsWithConfuse
    {
        get => _startsWithConfuse;
        set
        {
            AssertMutable();
            _startsWithConfuse = value;
        }
    }

    public int StackAmount
    {
        get => _stackAmount;
        set
        {
            AssertMutable();
            _stackAmount = value;
        }
    }

    /// <summary>Strength it starts with (0, then -2, -4... for replacements).</summary>
    public int StrengthOffset
    {
        get => _strengthOffset;
        set
        {
            AssertMutable();
            _strengthOffset = value;
        }
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<WhimsicalPower>(context, Creature, 1, Creature, null);
        await PowerCmd.Apply<HatFlutterPower>(context, Creature, FlutterAmount, Creature, null);
        if (StackAmount > 0) await PowerCmd.Apply<StackPower>(context, Creature, StackAmount, Creature, null);
        if (StrengthOffset != 0) await PowerCmd.Apply<StrengthPower>(context, Creature, StrengthOffset, Creature, null);
        ProcurorVisuals.HatFly(Creature);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var confuse = new MoveState(ConfuseMoveId, ConfuseMove, new StatusIntent(2));
        var flap = new MoveState(FlapMoveId, FlapMove, new MultiAttackIntent(FlapDamage, FlapHits));
        confuse.FollowUpState = flap;
        flap.FollowUpState = confuse;
        return new MonsterMoveStateMachine([confuse, flap], StartsWithConfuse ? confuse : flap);
    }

    private async Task ConfuseMove(IReadOnlyList<Creature> targets)
    {
        ProcurorVisuals.HatSpin(Creature);
        if (Trixie.Find(CombatState) is { } trixie) ProcurorVisuals.TrixieCast(trixie);
        await Cmd.Wait(0.3f);
        foreach (var target in targets)
        {
            if (target.IsDead || (target.Player ?? target.PetOwner) is not { } player || CombatState == null) continue;
            var onTop = await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<Dazed>(player), PileType.Draw, null, CardPilePosition.Top);
            var inDiscard = await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<Dazed>(player), PileType.Discard, null);
            if (LocalContext.IsMe(player))
            {
                CardCmd.PreviewCardPileAdd([onTop, inDiscard]);
                await Cmd.Wait(0.8f);
            }
        }
    }

    private async Task FlapMove(IReadOnlyList<Creature> targets)
    {
        ProcurorVisuals.HatLunge(Creature);
        if (Trixie.Find(CombatState) is { } trixie) ProcurorVisuals.TrixieAttack(trixie);
        await DamageCmd.Attack(FlapDamage).WithHitCount(FlapHits).FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash")
            .OnlyPlayAnimOnce()
            .Execute(null);
    }

    /// <summary>
    /// Flutter ran out: stunned for its next move, which is spent lifting off (Flutter back). Then it does the move it
    /// was going to do.
    /// </summary>
    public async Task Ground()
    {
        ProcurorVisuals.HatGround(Creature);
        await CreatureCmd.Stun(Creature, LiftOffMove, NextMove.StateId);
    }

    private async Task LiftOffMove(IReadOnlyList<Creature> targets)
    {
        ProcurorVisuals.HatLiftOff(Creature);
        await PowerCmd.Apply<HatFlutterPower>(new ThrowingPlayerChoiceContext(), Creature, FlutterAmount, Creature, null);
    }

    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromResource(SpritePath);
}
