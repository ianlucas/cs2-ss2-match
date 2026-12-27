/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

namespace Match;

// Keeps the server empty until another match is loaded, so SourceTV can finish what it is still
// broadcasting and recording.
public class SeriesEndedState : BaseState
{
    public override string Name => "none";

    public override void Load()
    {
        Runtime.Core.PlayerManager.KickAllPlayers(Rules.SeriesEndedKickReason);
        Config.ExecWarmup(isLockTeams: true);
    }
}
