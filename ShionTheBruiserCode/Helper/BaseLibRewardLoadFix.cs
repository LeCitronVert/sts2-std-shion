using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// BaseLib v3.4.9 (Workshop) saves the card rewards the game can't (filtered ones, like Generous Rewards' Rare cards)
/// as extra data, then rebuilds them on load with a CardReward constructor only newer game builds have (it takes a
/// CardSelectorStack). On a game without it, continuing a run on such a reward screen throws and the load hangs.
/// In that case BaseLib's load patch is swapped for <see cref="Prefix"/>: its saved card list (the pool the reward was
/// rolled from) becomes a filter on the cards' pools, and the reward rolls its cards again. Checked at runtime: does nothing once BaseLib and the game match again.
/// BaseLib's save data types are internal: read through reflection.
/// </summary>
public static class BaseLibRewardLoadFix
{
    private const string Ns = "BaseLib.Patches.Fixes.";

    private static MethodInfo? _tryGetExtData;

    public static void Apply(Harmony harmony)
    {
        try
        {
            var gameHasConstructor = typeof(CardReward).GetConstructors()
                .Any(c => c.GetParameters().Any(p => p.ParameterType.Name == "CardSelectorStack"));
            if (gameHasConstructor) return;

            var baseLibPrefix = AccessTools.TypeByName(Ns + "RewardFromSerializableExtPatch") is { } patchType
                ? AccessTools.Method(patchType, "Prefix")
                : null;
            _tryGetExtData = AccessTools.TypeByName(Ns + "RewardSerializationExt") is { } extType
                ? AccessTools.Method(extType, "TryGetExtData")
                : null;
            var original = AccessTools.Method(typeof(Reward), nameof(Reward.FromSerializable));
            if (baseLibPrefix == null || _tryGetExtData == null || original == null) return;

            var patches = Harmony.GetPatchInfo(original);
            if (patches == null || patches.Prefixes.All(p => p.PatchMethod != baseLibPrefix)) return;

            harmony.Unpatch(original, baseLibPrefix);
            harmony.Patch(original, prefix: new HarmonyMethod(AccessTools.Method(typeof(BaseLibRewardLoadFix), nameof(Prefix))));
            MainFile.Logger.Info("BaseLib's saved card reward loading needs a newer game: replaced by a compatible copy.");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not check BaseLib's saved card reward patch: {ex}");
        }
    }

    /// <summary>Replaces BaseLib's RewardFromSerializableExtPatch.Prefix on games without the CardSelectorStack constructor.</summary>
    private static bool Prefix(SerializableReward save, Player player, ref Reward __result)
    {
        if (save.RewardType != RewardType.Card || _tryGetExtData == null) return true;
        try
        {
            object?[] args = [save, null];
            if (_tryGetExtData.Invoke(null, args) is not true || args[1] is not { } ext) return true;

            var data = Traverse.Create(ext);
            var flags = (CardCreationFlags)data.Property<int>("Flags").Value;
            var isCustomPool = data.Property<bool>("IsCustomPool").Value;
            var customCardIds = data.Property<List<string>?>("CustomCardIds").Value;

            if (isCustomPool && customCardIds != null)
            {
                var source = (CardCreationSource)data.Property<int>("Source").Value;
                var rarityOdds = (CardRarityOddsType)data.Property<int>("RarityOdds").Value;
                var cards = customCardIds
                    .Select(id => ModelDb.GetByIdOrNull<CardModel>(ModelId.Deserialize(id)))
                    .OfType<CardModel>()
                    .ToList();
                if (cards.Count > 0)
                {
                    // The list is the pool the reward was rolled from (e.g. every Rare card of the character): roll
                    // OptionCount cards from it again, limited to exactly those cards
                    var ids = cards.Select(c => c.Id).ToHashSet();
                    var pools = cards.Select(c => c.Pool).Distinct().ToList();
                    var customOptions = new CardCreationOptions(pools, source, rarityOdds, c => ids.Contains(c.Id));
                    if (flags != 0) customOptions.WithFlags(flags);
                    __result = new CardReward(customOptions, save.OptionCount, player);
                    return false;
                }
                MainFile.Logger.Warn("Saved card reward: none of its cards exist anymore, falling back.");
            }

            var options = new CardCreationOptions(save.CardPoolIds.Select(ModelDb.GetById<CardPoolModel>).ToList(), save.Source, save.RarityOdds);
            if (flags != 0) options.WithFlags(flags);
            __result = new CardReward(options, save.OptionCount, player);
            return false;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not rebuild a saved card reward: {ex}");
            return true;
        }
    }
}
