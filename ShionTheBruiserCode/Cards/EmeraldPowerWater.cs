using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Helper;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Singletons;
using ShionTheBruiser.ShionTheBruiserCode.Strife;
using ShionTheBruiser.ShionTheBruiserCode.Visuals;

namespace ShionTheBruiser.ShionTheBruiserCode.Cards;

/// <summary>
/// Cyan Chaos Emerald Burst (Emerald Power, 3 (2)-cost Power): play a copy of every Power you've played this fight
/// (Emerald Powers excluded; each play counts, Replays don't), then end your turn.
/// The copies go straight to the Play pile, never through the Hand, so they can't look like Hand plays
/// (the Water passive would otherwise add Ethereal copies that die at the end of the turn).
/// Slal keeps spinning through it and shifts through each power's icon (<see cref="SlalVfx.StartFormStorm"/>); his Forms
/// skip their own (long) shapeshift meanwhile (<see cref="IsPlayingCopies"/>), so it resolves fast.
/// </summary>
[Pool(typeof(TokenCardPool))]
public class EmeraldPowerWater() : EmeraldPowerCard(3, TargetType.Self)
{
    public override ChaosEmeraldColor Color => ChaosEmeraldColor.Cyan;

    /// <summary>Players whose Water is playing its copies (set the same way on every client, from OnPlay).</summary>
    private static readonly HashSet<Player> PlayingCopies = [];

    /// <summary>True while this player's Water is playing its copies (Slal's Forms then skip their shapeshift).</summary>
    public static bool IsPlayingCopies(Player? player) => player != null && PlayingCopies.Contains(player);

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("Copies").WithMultiplier((card, _) => ((EmeraldPowerWater)card).PowersToCopy().Count),
    ];

    /// <summary>Every Power played this fight, in order (shared by OnPlay and the preview).</summary>
    private List<CardModel> PowersToCopy()
    {
        if (CombatState is null || !CombatManager.Instance.IsInProgress) return [];
        return CombatManager.Instance.History.CardPlaysStarted
            .Where(e => e.CardPlay.IsFirstInSeries)
            .Select(e => e.CardPlay.Card)
            .Where(c => c.Owner == Owner && c.Type == CardType.Power && c is not EmeraldPowerCard)
            .ToList();
    }

    protected override async Task OnEmeraldPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        // Snapshot first: the copies' own plays are added to the history
        var powers = PowersToCopy();
        // One bubble per Power, each inhaled by its copy before it plays
        var bubbles = powers.Count > 0 ? EmeraldBurstVfx.StartBubbles(Owner.Creature, powers.Count) : null;
        // Slal spins through all of them (visual only)
        var storm = powers.Count > 0 && Owner.Character is SlalTheEndless ? SlalVfx.StartFormStorm(Owner.Creature) : null;
        PlayingCopies.Add(Owner);
        try
        {
            if (powers.Count > 0) await Cmd.CustomScaledWait(EmeraldBurstVfx.BubblesAppearFastTime, EmeraldBurstVfx.BubblesAppearStandardTime);
            foreach (var power in powers)
            {
                if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead) return;
                var copy = combatState.CloneCard(power);
                Interesting.Mark(copy);
                await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Play, Owner);
                EmeraldBurstVfx.InhaleBubble(bubbles, copy);
                if (storm != null && SlalFormShiftSingleton.FindFormPower(copy) is { } formPower)
                {
                    // Forms are applied silently (SlalSilentFormPatch): the buff sound comes with the icon instead
                    SlalVfx.FormStormShift(storm, formPower.BigIcon,
                        SlalFormShiftSingleton.IsSlalForm(copy) && SlalFormShiftSingleton.IsFormNamed(formPower));
                }
                await Cmd.CustomScaledWait(EmeraldBurstVfx.InhaleFastTime, EmeraldBurstVfx.InhaleStandardTime);
                await CardCmd.AutoPlay(choiceContext, copy, null);
            }
        }
        finally
        {
            PlayingCopies.Remove(Owner);
            EmeraldBurstVfx.EndBubbles(bubbles);
            SlalVfx.EndFormStorm(storm);
        }
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead) return;
        PlayerCmd.EndTurn(Owner, false);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
