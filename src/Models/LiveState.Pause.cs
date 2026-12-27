/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
using SwiftlyS2.Shared.Commands;
using SwiftlyS2.Shared.Players;

namespace Match;

public partial class LiveState
{
    // The pause the game is in, if any.
    private (PlayerTeam? Team, string Type)? _pause = null;

    // The team that asked for a friendly pause, which the game only starts on the next freeze time.
    private PlayerTeam? _friendlyPauseTeam = null;

    public void DetectPauseChange()
    {
        var gameRules = Runtime.Core.EntitySystem.GetGameRules();
        if (gameRules == null || !gameRules.FreezePeriod)
            return;
        (PlayerTeam?, string)? pause =
            gameRules.TerroristTimeOutActive ? (Rules.GetTeamByCurrentSide(Team.T), "team")
            : gameRules.CTTimeOutActive ? (Rules.GetTeamByCurrentSide(Team.CT), "team")
            : gameRules.TechnicalTimeOut ? (null, "technical")
            : !gameRules.MatchWaitingForResume ? null
            : _friendlyPauseTeam != null ? (_friendlyPauseTeam, "tactical")
            : (null, "admin");
        if (pause.HasValue == _pause.HasValue)
            return;
        if (pause is (var team, var type))
        {
            // A friendly pause was already announced when the team asked for it.
            if (type != "tactical")
                AnnouncePause(team, type);
            Rules.SendEvent(PauseBeganEvent.Create(team, type));
        }
        else if (_pause is (var pausedTeam, var pausedType))
            Rules.SendEvent(MatchUnpausedEvent.Create(pausedTeam, pausedType));
        _pause = pause;
    }

    private static void AnnouncePause(PlayerTeam? team, string pauseType)
    {
        if (team != null)
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer["match.pause_start", Rules.GetChatPrefix(), team.DisplayName]
            );
        Rules.SendEvent(MatchPausedEvent.Create(team, pauseType));
    }

    public void OnPauseCommand(ICommandContext context)
    {
        var player = context.Sender;
        var team = player?.GetState()?.Team;
        if (team == null)
            return;
        if (!ConVars.IsFriendlyPause.Value)
        {
            player?.ExecuteCommand("callvote StartTimeOut");
            return;
        }
        if (IsWaitingForResume())
            return;
        Rules.ClearUnpauseRequests();
        _friendlyPauseTeam = team;
        AnnouncePause(team, "tactical");
        Runtime.Core.Engine.ExecuteCommand("mp_pause_match");
    }

    public void OnUnpauseCommand(ICommandContext context)
    {
        var team = context.Sender?.GetState()?.Team;
        if (team != null && ConVars.IsFriendlyPause.Value && IsWaitingForResume())
            RequestUnpause(team);
        else if (context.IsSentByAdmin())
        {
            Runtime.Log(
                sendToChat: true,
                message: Runtime.Core.Localizer[
                    "match.admin_unpause",
                    Rules.GetChatPrefix(true),
                    context.GetSenderName()
                ]
            );
            Unpause();
        }
    }

    // A friendly pause ends once both teams ask for it.
    private void RequestUnpause(PlayerTeam team)
    {
        if (team.HasRequestedUnpause)
            return;
        team.HasRequestedUnpause = true;
        if (team.Opposition.HasRequestedUnpause)
        {
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer[
                    "match.pause_unpause2",
                    Rules.GetChatPrefix(),
                    team.DisplayName
                ]
            );
            Unpause();
            return;
        }
        Timers.SetEveryChatInterval("FriendlyUnpauseInstructions", () =>
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer[
                    "match.pause_unpause1",
                    Rules.GetChatPrefix(),
                    team.DisplayName,
                    team.Opposition.DisplayName
                ]
            )
        );
    }

    private void Unpause()
    {
        _friendlyPauseTeam = null;
        Rules.ClearUnpauseRequests();
        Timers.Clear("FriendlyUnpauseInstructions");
        Runtime.Core.Engine.ExecuteCommand("mp_unpause_match");
    }

    private static bool IsWaitingForResume() =>
        Runtime.Core.EntitySystem.GetGameRules()?.MatchWaitingForResume == true;
}
