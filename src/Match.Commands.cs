/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
using SwiftlyS2.Shared.Commands;
using SwiftlyS2.Shared.Players;

namespace Match;

public partial class Match
{
    public void OnMatchStatusCommand(ICommandContext context)
    {
        if (!context.IsSentByAdmin())
            return;
        var message = "[MatchPlugin Status]\n\n";
        message += $"Mode: {(Rules.IsReserved ? "reserved" : "scrim")}\n";
        message += $"State: {Rules.State.GetType().Name}\n";
        message += $"Id: {Rules.Id ?? "(No ID)"}\n";
        message += $"Loaded from file?: {Rules.IsMatchLoaded}\n";
        message += "\n";
        foreach (var team in Rules.Teams)
        {
            message += $"[Team {team.Index}]\n";
            if (team.Players.Count == 0)
                message += "No players.\n";
            foreach (var player in team.Players)
            {
                message += $"{player.Name}";
                if (team.InGameLeader == player)
                    message += "[L]";
                message += player.Handle?.GetController()?.Team switch
                {
                    null => " (Disconnected)",
                    Team.T => " (Terrorist)",
                    Team.CT => " (CT)",
                    Team.Spectator => " (Spectator)",
                    var other => $" (Other={other})",
                };
                message += "\n";
            }
        }
        context.Sender?.SendConsole(message);
        Console.WriteLine(message);
    }

    public void OnMapCommand(ICommandContext context)
    {
        if (!context.IsSentByAdmin() || context.Args.Length != 1 || Rules.IsSeriesStarted)
            return;
        var mapName = context.Args[0].ToLower().Trim();
        if (!mapName.StartsWith("de_"))
            return;
        Runtime.Log(
            sendToChat: true,
            message: Core.Localizer[
                "match.admin_map",
                Rules.GetChatPrefix(true),
                context.GetSenderName()
            ]
        );
        Core.Engine.ExecuteCommand($"changelevel {mapName}");
    }

    public void OnRestartCommand(ICommandContext context)
    {
        if (!context.IsSentByAdmin())
            return;
        Runtime.Log(
            sendToChat: true,
            message: Core.Localizer[
                "match.admin_restart",
                Rules.GetChatPrefix(true),
                context.GetSenderName()
            ]
        );
        Rules.WaitForNextMatch();
    }

    public void OnMatchLoadCommand(ICommandContext context)
    {
        if (!context.IsSentByAdmin() || context.Args.Length != 1)
            return;
        if (!Rules.IsReserved)
        {
            FailMatchLoad(context, "Matches can only be loaded when match_mode is \"reserved\".");
            return;
        }
        // A team that didn't ready up in time may have forfeited, and the result isn't sent yet.
        if (
            Rules.State is not (IdleState or ReadyupWarmupState)
            || Rules.MapEndResult != null
            || Rules.Teams.Any(t => t.IsSurrendered)
        )
        {
            FailMatchLoad(context, "A match is already being played.");
            return;
        }
        var path = MatchConfig.ResolvePath(context.Args[0].Trim());
        MatchConfig config;
        try
        {
            config = MatchConfig.Read(path);
        }
        catch (Exception ex)
        {
            FailMatchLoad(context, ex.Message);
            return;
        }
        Rules.SendEvent(PreLoadMatchConfigEvent.Create(filename: path));
        foreach (var (name, value) in config.Cvars ?? [])
        {
            var command = $"{name} {value}";
            Runtime.Log($"Executing command: {command}");
            Core.Engine.ExecuteCommand(command);
        }
        // The commands above only run on the next frame.
        Core.Scheduler.NextWorldUpdate(() =>
        {
            if (config.Maplist.Count > 1 && !Rules.IsOvertimeEnabled)
                FailMatchLoad(
                    context,
                    "A match with more than one map needs overtime, but match_ot_max_rounds is 0."
                );
            else
                Rules.LoadMatch(config);
        });
    }

    private static void FailMatchLoad(ICommandContext context, string reason)
    {
        Runtime.Log($"Failed to load match: {reason}", force: true);
        context.Reply($"Failed to load match: {reason}");
        Rules.SendEvent(LoadMatchConfigFailedEvent.Create(reason));
    }
}
