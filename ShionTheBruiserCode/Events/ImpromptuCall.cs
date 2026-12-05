using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using ShionTheBruiser.ShionTheBruiserCode.Extensions;
using ShionTheBruiser.ShionTheBruiserCode.Helper;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Impromptu Call. Singleplayer only, playing as Shion, Ascension 8 or more. Any act.
/// A phone rings in Shion's pocket (picture 1); she answers, and it's him (picture 2). Then:
/// - "I'm good.": heal 12 HP.
/// - "Not against a LITTLE help...": 2 Colorless card rewards, add Guilty.
/// - "Honestly? Shit is fucked." (only with the Gunvolt mod, StsGunvoltCopen): add its Djinn's Wish
///   (<see cref="GunvoltInterop"/>). The title carries the Gunvolt mod's icon.
/// </summary>
public sealed class ImpromptuCall : DreamersEventModel
{
    private const int MinAscension = 8;
    private const int ColorlessRewards = 2;
    private const string IconKey = "Icon";

    private static string CallPortraitPath => "events/impromptu_call_2.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new HealVar(12),
        new DynamicVar("Rewards", ColorlessRewards),
    ];

    public override bool IsAllowed(IRunState runState) =>
        runState.Players.Count == 1
        && runState.Players[0].Character is Character.ShionTheBruiser
        && runState.AscensionLevel >= MinAscension;

    public override IEnumerable<string> GetAssetPaths(IRunState runState) =>
        [..base.GetAssetPaths(runState), CallPortraitPath];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [new EventOption(this, Answer, $"{Id.Entry}.pages.INITIAL.options.ANSWER")];

    private Task Answer()
    {
        if (LocalContext.IsMe(Owner) && NEventRoom.Instance is { } room)
        {
            room.SetPortrait(PreloadManager.Cache.GetTexture2D(CallPortraitPath));
        }

        List<EventOption> options =
        [
            new(this, Good, $"{Id.Entry}.pages.CALL.options.GOOD"),
            new(this, Help, $"{Id.Entry}.pages.CALL.options.HELP", HoverTipFactory.FromCardWithCardHoverTips<Guilty>()),
        ];
        if (GunvoltInterop.DjinnsWish is { } djinnsWish)
        {
            var title = L10NLookup($"{Id.Entry}.pages.CALL.options.HONEST.title");
            title.Add(new StringVar(IconKey, Godot.ResourceLoader.Exists(GunvoltInterop.IconPath)
                ? $"[img=36x36]{GunvoltInterop.IconPath}[/img] "
                : ""));
            options.Add(new EventOption(this, Honest, title,
                L10NLookup($"{Id.Entry}.pages.CALL.options.HONEST.description"),
                $"{Id.Entry}.pages.CALL.options.HONEST", [HoverTipFactory.FromCard(djinnsWish)]).ThatHasDynamicTitle());
        }

        SetEventState(L10NLookup($"{Id.Entry}.pages.CALL.description"), options);
        return Task.CompletedTask;
    }

    private async Task Good()
    {
        await CreatureCmd.Heal(Owner!.Creature, DynamicVars.Heal.BaseValue);
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.GOOD.description"));
    }

    private async Task Help()
    {
        var player = Owner!;
        List<Reward> rewards = [];
        for (var i = 0; i < ColorlessRewards; i++)
        {
            rewards.Add(new CardReward(CardCreationOptions.ForNonCombatWithDefaultOdds([ModelDb.CardPool<ColorlessCardPool>()]), 3, player));
        }
        await RewardsCmd.OfferCustom(player, rewards);
        await CardPileCmd.AddCurseToDeck<Guilty>(player);
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.HELP.description"));
    }

    private async Task Honest()
    {
        var player = Owner!;
        if (GunvoltInterop.DjinnsWish is { } djinnsWish)
        {
            var card = player.RunState.CreateCard(djinnsWish, player);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
        }
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.HONEST.description"));
    }
}
