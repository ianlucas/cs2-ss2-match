/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

namespace Match;

// A reserved server without a match. Until one is loaded, players are either kept out, so SourceTV
// can finish what it is still broadcasting and recording, or spectate.
public class IdleState : BaseState
{
    public override string Name => "none";

    public override void Load()
    {
        if (Rules.IsClosed)
            Runtime.Core.PlayerManager.KickAllHumans(Rules.ClosedKickReason);
        Cstv.Stop();
        Cstv.SetEnabled(ConVars.IsTvRecord.Value);
        if (Rules.ChangeMapIfNeeded())
            return;
        Config.ExecWarmup(isLockTeams: true);
        Rules.EnforceLockedTeams();
    }
}
