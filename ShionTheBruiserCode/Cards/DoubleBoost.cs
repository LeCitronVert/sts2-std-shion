using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Colorless Team-Up (anyone → anyone), Uncommon, costs X for both: deal 7 (9) damage X times, X being the Initiator's
/// plus the Partner's. Each play of it (the Initiator's, then the Partner's) sings the next line of the song
/// (<see cref="Sing"/>).
/// </summary>
public class DoubleBoost() : ColorlessTeamUpCard(0,
    CardType.Attack,
    TargetType.AnyEnemy,
    CardRarity.Uncommon)
{
    private const string InitiatorXKey = "InitiatorX";
    private const string SongTable = "combat_messages";
    private const string SongKey = "SHIONTHEBRUISER-DOUBLE_BOOST.song";

    public override CharacterModel? PartnerCharacter => null;

    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(7M, ValueProp.Move),
        new DynamicVar(InitiatorXKey, 0),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        // The Initiator's card shows their X, the Partner's copy the total
        new CalculatedVar("HitAmount").WithMultiplier((card, _) => card.CombatState is null
            ? 0
            : PreviewHelper.XValue(card) + card.DynamicVars[InitiatorXKey].IntValue),
    ];

    protected override void PrepareCopy(TeamUpCard copy, CardPlay play)
    {
        copy.DynamicVars[InitiatorXKey].BaseValue = ResolveEnergyXValue();
    }

    protected override async Task OnTeamUp(PlayerChoiceContext choiceContext, CardPlay play, Player initiator, Player partner)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var hits = UntelegraphAttacks.ActualHits(this, DynamicVars[InitiatorXKey].IntValue + ResolveEnergyXValue());
        if (hits <= 0) return;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitCount(hits)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card == this) Sing();
        return Task.CompletedTask;
    }

    /// <summary>
    /// The card's owner sings the next line in a speech bubble (visual only). The lines are song.0, song.1... in
    /// combat_messages.json, as many as there are, looping; one still set to "TODO" shows nothing. In parentheses for
    /// characters who don't speak (Silent, Defect) or that the mod doesn't know.
    /// </summary>
    private void Sing()
    {
        var count = 0;
        while (new LocString(SongTable, $"{SongKey}.{count}").Exists()) count++;
        if (count == 0) return;

        var alreadyPlayed = CombatManager.Instance.History.CardPlaysStarted.Count(e => e.CardPlay.Card is DoubleBoost);
        var line = new LocString(SongTable, $"{SongKey}.{alreadyPlayed % count}");
        if (line.GetRawText() == "TODO") return;

        if (CosmoEnding.KeyOf(Owner) is "SILENT" or "DEFECT" or "OTHER")
        {
            var quiet = new LocString(SongTable, $"{SongKey}.quiet");
            quiet.Add("Line", line.GetFormattedText());
            line = quiet;
        }
        TalkCmd.Play(line, Owner.Creature, VfxColor.White, VfxDuration.Long);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
    }
}
