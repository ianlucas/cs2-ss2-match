/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Commands;

namespace Match;

public partial class LiveState
{
    private PlayerTeam? _surrenderingTeam;
    private bool _canSurrender = false;

    public void OnSurrenderCommand(ICommandContext context)
    {
        var player = context.Sender?.GetState();
        if (player == null || !_canSurrender)
            return;
        var team = player.Team;
        // One team votes at a time.
        if (_surrenderingTeam != null && _surrenderingTeam != team)
            return;
        if (team.SurrenderVotes.Contains(player.SteamID))
            return;
        team.SurrenderVotes.Add(player.SteamID);
        var voters = team.Players.Where(p => !p.IsBot && p.Handle != null).ToList();
        var neededVotes = voters.Count;
        // The votes of those who left don't count.
        if (voters.All(p => team.SurrenderVotes.Contains(p.SteamID)))
            Surrender(team);
        else if (_surrenderingTeam == null)
        {
            _surrenderingTeam = team;
            team.SendChat(
                Runtime.Core.Localizer[
                    "match.surrender_start",
                    Rules.GetChatPrefix(),
                    player.Name,
                    neededVotes,
                    ConVars.SurrenderTimeout.Value
                ]
            );
            Timers.Set("SurrenderTimeout", ConVars.SurrenderTimeout.Value, () =>
                OnSurrenderTimeout(team)
            );
        }
    }

    private static void Surrender(PlayerTeam team)
    {
        Runtime.Core.PlayerManager.SendChat(
            Runtime.Core.Localizer[
                "match.surrender_success",
                Rules.GetChatPrefix(),
                team.DisplayName
            ]
        );
        team.Score = 0;
        team.Opposition.Score = 1;
        ForfeitMap(team);
    }

    private void OnSurrenderTimeout(PlayerTeam team)
    {
        _surrenderingTeam = null;
        team.SurrenderVotes.Clear();
        team.SendChat(Runtime.Core.Localizer["match.surrender_fail", Rules.GetChatPrefix()]);
    }
}
