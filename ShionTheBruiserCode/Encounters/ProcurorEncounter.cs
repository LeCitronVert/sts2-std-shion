using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using ShionTheBruiser.ShionTheBruiserCode.Monsters;

namespace ShionTheBruiser.ShionTheBruiserCode.Encounters;

/// <summary>
/// The Procuror (Trixie), fought from the Author Trial (Events/AuthorTrial.cs). Never in an act's encounter pool.
/// Four Whimsical Hats (2 start with Confuse, 2 with Flap) in front, Trixie at the back (she acts last: she does nothing,
/// but checks the Stuns at the end of the enemy turn).
/// Won normally: normal rewards, plus Whimsical Hat (added by the event). Cornered (every player Stunned): no rewards.
/// </summary>
public sealed class ProcurorEncounter() : CustomEncounterModel(RoomType.Monster)
{
    private const string TrixieSlot = "trixie";
    private static readonly string[] HatSlots = ["hat0", "hat1", "hat2", "hat3"];

    private bool _cornered;

    /// <summary>Set by Trixie when every player got Stunned.</summary>
    public bool Cornered
    {
        get => _cornered;
        set
        {
            AssertMutable();
            _cornered = value;
        }
    }

    public override bool ShouldGiveRewards => !Cornered;

    public override bool IsValidForAct(ActModel act) => false;

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<WhimsicalHatMonster>(), ModelDb.Monster<Trixie>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        var monsters = new List<(MonsterModel, string?)>();
        for (var i = 0; i < HatSlots.Length; i++)
        {
            var hat = (WhimsicalHatMonster)ModelDb.Monster<WhimsicalHatMonster>().ToMutable();
            hat.StartsWithConfuse = i % 2 == 0;
            monsters.Add((hat, HatSlots[i]));
        }
        monsters.Add((ModelDb.Monster<Trixie>().ToMutable(), TrixieSlot));
        return monsters;
    }

    public override IReadOnlyList<string> Slots => [.. HatSlots, TrixieSlot];

    public override string? CustomScenePath => Path.Join(MainFile.ResPath, "scenes", "encounters", "procuror.tscn");

    public override float GetCameraScaling() => 0.85f; //todo : choose value
}
