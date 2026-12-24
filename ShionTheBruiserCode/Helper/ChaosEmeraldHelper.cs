using System.Text.Json;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves;
using ShionTheBruiser.ShionTheBruiserCode.Character;
using ShionTheBruiser.ShionTheBruiserCode.Enums;
using ShionTheBruiser.ShionTheBruiserCode.Powers;
using ShionTheBruiser.ShionTheBruiserCode.Relics;
using FileAccess = Godot.FileAccess;

namespace ShionTheBruiser.ShionTheBruiserCode.Helper;

/// <summary>
/// Shared logic for the Chaos Emerald sidequest:
/// Seek (rest site) → Special Stage (Quest card) → Elite challenge → Chaos Emerald relic → win the run to unlock it.
/// </summary>
public static class ChaosEmeraldHelper
{
    public static readonly ChaosEmeraldColor[] AllColors = Enum.GetValues<ChaosEmeraldColor>();

    /// <summary>
    /// Whether the player already used Seek this run. Saved with the run. Limits Seek to once per run, unless the player
    /// has the multi-Seek epoch (see <see cref="CanSeek"/>).
    /// </summary>
    public static readonly SavedSpireField<Player, bool> HasSought = new(() => false, "ChaosEmeraldSought");

    // ── Character ↔ Emerald ──────────────────────────────────────────────────

    public static ChaosEmeraldColor ColorFor(CharacterModel? character) => character switch
    {
        Character.ShionTheBruiser => ChaosEmeraldColor.Purple,
#if STS2_BETA
        Fool => ChaosEmeraldColor.Purple,
#endif
        SlalTheEndless => ChaosEmeraldColor.Cyan,
        Silent => ChaosEmeraldColor.Green,
        Regent => ChaosEmeraldColor.Yellow,
        Defect or FryTheCommander => ChaosEmeraldColor.Blue,
        Ironclad or SeelsTheReckless => ChaosEmeraldColor.Red,
        // Other mods' characters, by ID (no dependency on them). Copen and Gunvolt are one character.
        { Id.Entry: Strife.FinishThisCards.GunvoltId } => ChaosEmeraldColor.Cyan,
        { Id.Entry: EudenInterop.CharacterId } => ChaosEmeraldColor.Purple,
        _ => ChaosEmeraldColor.Grey,
    };

    public static ChaosEmeraldColor ColorFor(Player player) => ColorFor(player.Character);

    public static string ColorKey(ChaosEmeraldColor color) => color.ToString().ToLowerInvariant();

    public static RelicModel SoloRelic(ChaosEmeraldColor color) => color switch
    {
        ChaosEmeraldColor.Purple => ModelDb.Relic<PurpleChaosEmerald>(),
        ChaosEmeraldColor.Cyan => ModelDb.Relic<CyanChaosEmerald>(),
        ChaosEmeraldColor.Green => ModelDb.Relic<GreenChaosEmerald>(),
        ChaosEmeraldColor.Yellow => ModelDb.Relic<YellowChaosEmerald>(),
        ChaosEmeraldColor.Blue => ModelDb.Relic<BlueChaosEmerald>(),
        ChaosEmeraldColor.Red => ModelDb.Relic<RedChaosEmerald>(),
        _ => ModelDb.Relic<GreyChaosEmerald>(),
    };

    /// <summary>The Emerald Power card each Chaos Emerald gives (canonical model).</summary>
    public static Cards.EmeraldPowerCard EmeraldPowerCard(ChaosEmeraldColor color) => color switch
    {
        ChaosEmeraldColor.Purple => ModelDb.Card<Cards.EmeraldPowerVision>(),
        ChaosEmeraldColor.Cyan => ModelDb.Card<Cards.EmeraldPowerWater>(),
        ChaosEmeraldColor.Green => ModelDb.Card<Cards.EmeraldPowerIvy>(),
        ChaosEmeraldColor.Yellow => ModelDb.Card<Cards.EmeraldPowerSlow>(),
        ChaosEmeraldColor.Blue => ModelDb.Card<Cards.EmeraldPowerAvatar>(),
        ChaosEmeraldColor.Red => ModelDb.Card<Cards.EmeraldPowerBullet>(),
        _ => ModelDb.Card<Cards.EmeraldPowerExtra>(),
    };

    /// <summary>Colors of the Chaos Emerald relics the player holds, in display order.</summary>
    public static IReadOnlyList<ChaosEmeraldColor> HeldColors(Player player) =>
        AllColors.Where(c => player.Relics.Any(r => r is ChaosEmeraldRelic emerald && emerald.Color == c)).ToList();

    /// <summary>
    /// True if the player holds the Emerald of their own character.
    /// </summary>
    public static bool HasOwnEmerald(Player player)
    {
        var color = ColorFor(player);
        return player.Relics.Any(r => r is ChaosEmeraldRelic emerald && emerald.Color == color);
    }

    /// <summary>
    /// Emeralds the player can still pick on the Seek wheel: not held, and not already promised by an Emerald Challenge in
    /// their deck.
    /// </summary>
    public static IReadOnlyList<ChaosEmeraldColor> SeekableColors(Player player)
    {
        var pending = player.Deck.Cards.OfType<Cards.SpecialStage>().SelectMany(s => s.EmeraldColors).ToHashSet();
        var held = HeldColors(player);
        return AllColors.Where(c => !held.Contains(c) && !pending.Contains(c)).ToList();
    }

    /// <summary>
    /// Whether the player's character had beaten the Act 4 Architect on their profile when the run started (since
    /// 2026-12-02; was the profile-wide <see cref="Timeline.DreamersTodo1Epoch"/>). Set once when the run's players are
    /// made, from each player's synced unlock extras (<see cref="Ancients.CosmoUnlockExtras.ArchitectClearedBy"/>), and
    /// saved with the run, so every client agrees and it survives save/load.
    /// </summary>
    public static readonly SavedSpireField<Player, bool> SeekMultiple = new(() => false, "ChaosEmeraldSeekMultiple");

    public static bool CanSeekMultiple(Player player) => SeekMultiple.Get(player);

    /// <summary>
    /// Since 2026-11-30, two modes:
    /// <list type="bullet">
    /// <item>Default: once per run, only while the player doesn't hold their own character's Emerald (it's the one sought).</item>
    /// <item>With <see cref="CanSeekMultiple"/>: the 11-29 Seek wheel, at every rest site while some Emerald can still be
    /// sought.</item>
    /// </list>
    /// </summary>
    public static bool CanSeek(Player player) => CanSeekMultiple(player)
        ? SeekableColors(player).Count > 0
        : !HasSought.Get(player) && SeekableColors(player).Contains(ColorFor(player));

    // ── Elite challenges ─────────────────────────────────────────────────────

    /// <summary>
    /// The challenges each player already won, which stay on for every later Elite fight of the run even though their
    /// Emerald Challenge card left the Deck (since 2026-12-14). <see cref="WonBits"/> bits per color: how many times that
    /// color was won (duplicated cards stack). Applied by <see cref="Singletons.EmeraldChallengeSingleton"/>.
    /// </summary>
    public static readonly SavedSpireField<Player, int> WonChallenges = new(() => 0, "ChaosEmeraldWonChallenges");

    private const int WonBits = 4;
    private const int WonMax = (1 << WonBits) - 1;

    public static int WonChallengeStacks(Player player, ChaosEmeraldColor color) =>
        (WonChallenges.Get(player) >> ((int)color * WonBits)) & WonMax;

    public static void AddWonChallenge(Player player, ChaosEmeraldColor color)
    {
        if (WonChallengeStacks(player, color) >= WonMax) return;
        WonChallenges.Set(player, WonChallenges.Get(player) + (1 << ((int)color * WonBits)));
    }

    private static readonly AccessTools.FieldRef<RitualPower, bool> RitualSkipsNextTurnEnd =
        AccessTools.FieldRefAccess<RitualPower, bool>("_wasJustAppliedByEnemy");

    /// <summary>
    /// Applies one stack of the Special Stage challenge of that color. Challenges affect the whole team.
    /// </summary>
    public static async Task ApplyChallenge(ChaosEmeraldColor color, ICombatState combatState, Player source,
        PlayerChoiceContext choiceContext)
    {
        var players = combatState.Players.Select(p => p.Creature).Where(c => c.IsAlive).ToList();
        switch (color)
        {
            case ChaosEmeraldColor.Purple:
                foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive).ToList())
                {
                    await PowerCmd.Apply<PurpleEmeraldChallenge>(choiceContext, enemy, 1, null, null);
                }
                break;
            case ChaosEmeraldColor.Cyan:
                await PowerCmd.Apply<CyanEmeraldChallenge>(choiceContext, players, 1, null, null);
                break;
            case ChaosEmeraldColor.Green:
                await PowerCmd.Apply<GreenEmeraldChallenge>(choiceContext, players, 1, null, null);
                break;
            case ChaosEmeraldColor.Yellow:
                await PowerCmd.Apply<YellowEmeraldChallenge>(choiceContext, players, 1, null, null);
                break;
            case ChaosEmeraldColor.Blue:
                await PowerCmd.Apply<BlueEmeraldChallenge>(choiceContext, players, 1, null, null);
                break;
            case ChaosEmeraldColor.Red:
                foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive).ToList())
                {
                    // Red aura and 💢 on Strength gains (visual marker only)
                    Visuals.EmeraldChallengeVfx.MarkRed(enemy);
                    var hadRitual = enemy.HasPower<RitualPower>();
                    await PowerCmd.Apply<RitualPower>(choiceContext, enemy, 1, enemy, null);
                    // On live, an enemy's new Ritual always skips one turn end, made for enemies gaining it during their own
                    // turn. Given before their turn, it must work from the first one (the beta already does that).
                    if (!hadRitual && combatState.CurrentSide == CombatSide.Player && enemy.GetPower<RitualPower>() is { } ritual)
                    {
                        RitualSkipsNextTurnEnd(ritual) = false;
                    }
                }
                break;
            default:
                await PowerCmd.Apply<GreyEmeraldChallenge>(choiceContext, players, 1, null, null);
                break;
        }
    }


    // ── Save file (per profile, local machine only) ──────────────────────────

    private const string SaveFileName = "shionthebruiser_chaos_emeralds.json";

    private static HashSet<ChaosEmeraldColor>? _unlocked;
    private static int? _unlockedProfileId;

    private static string SavePath => SaveManager.Instance.GetProfileScopedPath(SaveFileName);

    public static IReadOnlySet<ChaosEmeraldColor> UnlockedColors
    {
        get
        {
            var profileId = SaveManager.Instance.CurrentProfileId;
            if (_unlocked == null || _unlockedProfileId != profileId)
            {
                _unlocked = LoadUnlocked();
                _unlockedProfileId = profileId;
            }
            return _unlocked;
        }
    }

    public static bool IsUnlocked(ChaosEmeraldColor color) => UnlockedColors.Contains(color);

    public static bool AllUnlocked() => AllColors.All(IsUnlocked);

    public static void Unlock(IEnumerable<ChaosEmeraldColor> colors)
    {
        var unlocked = (HashSet<ChaosEmeraldColor>)UnlockedColors;
        var changed = false;
        foreach (var color in colors)
        {
            changed |= unlocked.Add(color);
        }
        if (changed) SaveUnlocked(unlocked);
    }

    private static HashSet<ChaosEmeraldColor> LoadUnlocked()
    {
        var result = new HashSet<ChaosEmeraldColor>();
        try
        {
            if (!FileAccess.FileExists(SavePath)) return result;
            using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
            var names = JsonSerializer.Deserialize<List<string>>(file.GetAsText()) ?? [];
            foreach (var name in names)
            {
                if (Enum.TryParse<ChaosEmeraldColor>(name, out var color)) result.Add(color);
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not read Chaos Emerald save file: {ex}");
        }
        return result;
    }

    private static void SaveUnlocked(HashSet<ChaosEmeraldColor> unlocked)
    {
        try
        {
            var json = JsonSerializer.Serialize(AllColors.Where(unlocked.Contains).Select(c => c.ToString()).ToList());
            using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
            if (file == null)
            {
                MainFile.Logger.Error($"Could not open Chaos Emerald save file for writing: {FileAccess.GetOpenError()}");
                return;
            }
            file.StoreString(json);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not write Chaos Emerald save file: {ex}");
        }
    }
}
