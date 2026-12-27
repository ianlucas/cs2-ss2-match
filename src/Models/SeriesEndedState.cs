/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;

namespace Match;

// Keeps players out until another match is loaded, so SourceTV can finish what it is still
// broadcasting and recording. Admins can stay, but teams are locked, so they can only spectate.
public class SeriesEndedState : BaseState
{
    public override string Name => "none";

    public override void Load()
    {
        Runtime.Core.PlayerManager.KickAllPlayersExceptAdmins(Rules.SeriesEndedKickReason);
        foreach (var player in Runtime.Core.PlayerManager.GetActualPlayers())
            if (player.IsRootAdmin())
                player.ChangeTeam(Team.Spectator);
        Config.ExecWarmup(isLockTeams: true);
    }
}
