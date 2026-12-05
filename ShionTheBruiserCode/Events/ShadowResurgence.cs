using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using ShionTheBruiser.ShionTheBruiserCode.Encounters;
using ShionTheBruiser.ShionTheBruiserCode.Patches;
using ShionTheBruiser.ShionTheBruiserCode.Relics;
using ShionTheBruiser.ShionTheBruiserCode.Strife;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Shadow Resurgence. Collaborative (shared: the players vote, the winning option runs for everyone).
/// Needs a Shion in the team, and every Shion above 50% HP. Any act.
/// Abby has reverted to a Shadow Pokémon. Text by point of view: Shion, another Dreamers character, anyone else.
/// - Let her take it out: Shions take 15 damage and gain Abby the Absol. Other players gain 55 Gold and Master Ball.
/// - Try and exhaust her: survive Abby's attacks for 3 turns (<see cref="ShadowAbbyEncounter"/>). Then Shions gain
///   Abby, the Mega Absol (replaces Abby the Absol) and a Regen Potion; other players gain 140 Gold, a Regen Potion
///   and Master Ball. No regular combat rewards.
/// A Shion who already has that Abby gets no second one; nobody gets a second Master Ball.
/// </summary>
public sealed class ShadowResurgence : DreamersEventModel
{
    private const string GoldKey = "LetHerGold";

    private enum Pov { Shion, Dreamer, Other }

    public override bool IsShared => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(15, ValueProp.Unblockable | ValueProp.Unpowered),
        new DynamicVar(GoldKey, 55),
        new GoldVar(140),
    ];

    private static bool IsShion(Player player) => player.Character is Character.ShionTheBruiser;

    public override bool IsAllowed(IRunState runState)
    {
        var shions = runState.Players.Where(IsShion).ToList();
        return shions.Count > 0 && shions.All(p => p.Creature.CurrentHp * 2 > p.Creature.MaxHp);
    }

    private Pov PointOfView => Owner switch
    {
        { } p when IsShion(p) => Pov.Shion,
        { } p when StrifeDialogueEvent.IsDreamersCharacter(p.Character) => Pov.Dreamer,
        _ => Pov.Other,
    };

    /// <summary>Page keys by point of view: X_SHION, X_DREAMER, or X for anyone else.</summary>
    private LocString Page(string page, bool dreamerVariant = true)
    {
        var suffix = PointOfView switch
        {
            Pov.Shion => "_SHION",
            Pov.Dreamer when dreamerVariant => "_DREAMER",
            _ => "",
        };
        return L10NLookup($"{Id.Entry}.pages.{page}{suffix}.description");
    }

    public override LocString InitialDescription => Page("INITIAL");

    /// <summary>Singleplayer: the only player is a Shion (see IsAllowed), so nothing about other players shows.</summary>
    private bool IsSolo => Owner is { } p && p.RunState.Players.Count <= 1;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var solo = IsSolo;
        IEnumerable<IHoverTip> masterBall = solo ? [] : HoverTipFactory.FromRelic<MasterBall>();
        return
        [
            new(this, LetHerTakeItOut, $"{Id.Entry}.pages.INITIAL.options.{(solo ? "LET_HER_SOLO" : "LET_HER")}",
                [..HoverTipFactory.FromRelic<AbbyTheAbsol>(), ..masterBall]),
            new(this, TryToExhaustHer, $"{Id.Entry}.pages.INITIAL.options.EXHAUST",
                [..HoverTipFactory.FromRelic<AbbyTheMegaAbsol>(), ..masterBall]),
        ];
    }

    private async Task LetHerTakeItOut()
    {
        var player = Owner!;
        if (IsShion(player))
        {
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), player.Creature, DynamicVars.Damage.BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered, null, null);
            if (!player.Relics.Any(r => r is AbbyTheAbsol))
            {
                await RelicCmd.Obtain(ModelDb.Relic<AbbyTheAbsol>().ToMutable(), player);
            }
        }
        else
        {
            await PlayerCmd.GainGold(DynamicVars[GoldKey].BaseValue, player);
            await ObtainMasterBall(player);
        }
        SetEventFinished(Page("LET_HER", dreamerVariant: false));
    }

    private Task TryToExhaustHer()
    {
        SetEventState(L10NLookup($"{Id.Entry}.pages.EXHAUST.description"),
            [new EventOption(this, Fight, $"{Id.Entry}.pages.EXHAUST.options.FIGHT")]);
        return Task.CompletedTask;
    }

    private Task Fight()
    {
        EnterCombatWithoutExitingEvent<ShadowAbbyEncounter>([], shouldResumeAfterCombat: true);
        return Task.CompletedTask;
    }

    public override async Task Resume(AbstractRoom exitedRoom)
    {
        if (exitedRoom is not CombatRoom combatRoom)
        {
            await base.Resume(exitedRoom);
            return;
        }

        var player = Owner!;
        SetEventFinished(Page("RESCUED"));

        List<Reward> rewards = [];
        if (IsShion(player))
        {
            if (!player.Relics.Any(r => r is AbbyTheMegaAbsol))
            {
                rewards.Add(new RelicReward(ModelDb.Relic<AbbyTheMegaAbsol>().ToMutable(), player));
            }
        }
        else
        {
            rewards.Add(new GoldReward((int)DynamicVars.Gold.BaseValue, player));
            if (!player.Relics.Any(r => r is MasterBall))
            {
                rewards.Add(new RelicReward(ModelDb.Relic<MasterBall>().ToMutable(), player));
            }
        }
        rewards.Add(new PotionReward(ModelDb.Potion<RegenPotion>().ToMutable(), player));

        if (combatRoom.ExtraRewards.TryGetValue(player, out var extras)) rewards.AddRange(extras);
        await RescuedRewardsHeaderPatch.Offer(player, () => RewardsCmd.OfferCustom(player, rewards));
    }

    private static async Task ObtainMasterBall(Player player)
    {
        if (player.Relics.Any(r => r is MasterBall)) return;
        await RelicCmd.Obtain(ModelDb.Relic<MasterBall>().ToMutable(), player);
    }
}
