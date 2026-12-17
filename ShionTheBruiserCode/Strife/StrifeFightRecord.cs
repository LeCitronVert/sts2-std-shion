using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using ShionTheBruiser.ShionTheBruiserCode.Relics;

namespace ShionTheBruiser.ShionTheBruiserCode.Strife;

/// <summary>
/// What happened to each player during the Act 4 Architect fight, for Cosmo's comments in the ending
/// (<see cref="CosmoEnding"/>). Only kept in memory: after a reload in the ending she just skips the comment.
/// Cosmetic only.
/// </summary>
public static class StrifeFightRecord
{
    public sealed class Entry
    {
        public bool TookAttackDamage { get; set; }
        public bool ReachedHalfHp { get; set; }
        public bool UsedNoEmerald { get; set; }
        public bool UsedAllEmeralds { get; set; }
        /// <summary>The fight was won: the emerald flags are filled in.</summary>
        public bool Complete { get; set; }
    }

    private static readonly Dictionary<ulong, Entry> Entries = new();

    /// <summary>Null when the fight wasn't won in this session.</summary>
    public static Entry? Of(Player player) =>
        Entries.TryGetValue(player.NetId, out var entry) && entry.Complete ? entry : null;

    public static void Reset() => Entries.Clear();

    private static Entry Get(Player player)
    {
        if (!Entries.TryGetValue(player.NetId, out var entry)) Entries[player.NetId] = entry = new Entry();
        return entry;
    }

    public static void NoteAttackDamage(Player player) => Get(player).TookAttackDamage = true;

    public static void NoteHp(Creature creature)
    {
        if (creature.Player is { } player && creature.CurrentHp * 2 <= creature.MaxHp) Get(player).ReachedHalfHp = true;
    }

    /// <summary>At the Architect's defeat, before the end of combat resets the emeralds.</summary>
    public static void Complete(IEnumerable<Player> players)
    {
        foreach (var player in players)
        {
            var emeralds = player.Relics.OfType<ChaosEmeraldRelic>().ToList();
            var entry = Get(player);
            entry.UsedNoEmerald = emeralds.Count > 0 && emeralds.All(e => !e.UsedThisCombat);
            entry.UsedAllEmeralds = emeralds.Count > 0 && emeralds.All(e => e.UsedThisCombat);
            entry.Complete = true;
        }
    }
}
