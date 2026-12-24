using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace ShionTheBruiser.ShionTheBruiserCode.Visuals;

/// <summary>
/// An Energy Attack on ALL enemies that fires the game's Hyperbeam instead of blasts (<see cref="EnergyBlast"/>): one pose
/// and one beam, then every hit lands while it fires.
/// </summary>
public static class EnergyBeam
{
    /// <summary>From slightly in front of the attacker, like the blasts.</summary>
    private static readonly Vector2 LaunchOffset = new(90f, -20f);

    // Between two hits, so they can be told apart
    private const float FastHitTime = 0.08f;
    private const float StandardHitTime = 0.14f;

    /// <summary>Replaces <c>WithAttackerAnim</c>.</summary>
    public static AttackCommand WithEnergyBeam(this AttackCommand command, CardModel card)
    {
        var attacker = card.Owner.Creature;
        return command
            // No delay: the beam charges during the pose, which lasts about as long as the two parts of the beam
            .WithAttackerAnim(Character.ShionTheBruiser.GetEnergyAnimIfApplicable(card.Owner.Character), 0f)
            .OnlyPlayAnimOnce()
            .AfterAttackerAnim(async () =>
            {
                if (Enemies(attacker).LastOrDefault() is not { } last || Source(attacker) is not { } from) return;
                if (NHyperbeamVfx.Create(from, last.VfxSpawnPosition) is not { } beam) return;
                NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(beam);
                await Cmd.Wait(NHyperbeamVfx.hyperbeamAnticipationDuration);
            })
            .BeforeDamage(async () =>
            {
                if (Source(attacker) is not { } from) return;
                foreach (var enemy in Enemies(attacker))
                {
                    NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(NHyperbeamImpactVfx.Create(from, enemy.VfxSpawnPosition));
                }
                await Cmd.CustomScaledWait(FastHitTime, StandardHitTime);
            });
    }

    private static Vector2? Source(Creature attacker) => attacker.GetCreatureNode()?.VfxSpawnPosition + LaunchOffset;

    private static List<NCreature> Enemies(Creature attacker) =>
        attacker.CombatState?.HittableEnemies.Select(enemy => enemy.GetCreatureNode()).OfType<NCreature>().ToList() ?? [];
}
