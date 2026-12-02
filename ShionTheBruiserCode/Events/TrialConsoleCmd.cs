using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace ShionTheBruiser.ShionTheBruiserCode.Events;

/// <summary>
/// Debug console: "trial author" / "trial ninja" / "trial vanilla" jumps to The Trial with that defendant forced for
/// the next Accept ("vanilla" = the game's own roll among its 3). Plain "event TRIAL" keeps the normal 1-in-5 rolls,
/// which are seeded, so the same floor always gives the same defendant.
/// Networked: every client gets the same forced defendant.
/// </summary>
public class TrialConsoleCmd : AbstractConsoleCmd
{
    private static readonly string[] Defendants = ["author", "ninja", "vanilla"];

    public override string CmdName => "trial";

    public override string Args => "<author|ninja|vanilla>";

    public override string Description => "Jumps to The Trial with a forced defendant.";

    public override bool IsNetworked => true;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (!RunManager.Instance.IsInProgress || issuingPlayer == null)
        {
            return new CmdResult(success: false, "A run is currently not in progress!");
        }

        var defendant = args.Length > 0 ? args[0].ToLowerInvariant() : "author";
        NinjaTrialPatch.ForcedDefendant = defendant switch
        {
            "author" => NinjaTrialPatch.Defendant.Author,
            "ninja" => NinjaTrialPatch.Defendant.Ninja,
            "vanilla" => NinjaTrialPatch.Defendant.Vanilla,
            _ => null,
        };
        if (NinjaTrialPatch.ForcedDefendant == null)
        {
            return new CmdResult(success: false, $"Unknown defendant '{defendant}'. Use: {string.Join(", ", Defendants)}");
        }

        // EnterRoomDebug, not EnterRoom: it starts the combat replay (RecordInitialState). Without it, the Author's fight
        // dies on its first checksum ("RecordInitialState must be called first") once an earlier fight stopped the replay.
        var task = RunManager.Instance.EnterRoomDebug(RoomType.Event, MapPointType.Unknown, ModelDb.Event<Trial>());
        return new CmdResult(task, success: true, $"Jumped to The Trial, defendant: {defendant}");
    }

    public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
    {
        if (args.Length <= 1) return CompleteArgument(Defendants, [], args.FirstOrDefault() ?? "");
        return new CompletionResult { Type = CompletionType.Argument, ArgumentContext = CmdName };
    }
}
