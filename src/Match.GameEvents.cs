/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Get5.Events;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;

namespace Match;

public partial class Match
{
    public HookResult OnPlayerChat(EventPlayerChat @event)
    {
        var player = @event.UserIdPlayer;
        if (player == null)
            return HookResult.Continue;
        var message = @event.Text.Trim();
        if (message.Length == 0)
            return HookResult.Continue;
        Rules.SendEvent(
            OnPlayerSayEvent.Create(player, @event.TeamOnly ? "say_team" : "say", message)
        );
        return HookResult.Continue;
    }

    // Sent from the player_disconnect pre-hook, which the game fires before it removes the
    // controller of a player that never joined a team (e.g. kicked while loading). By
    // OnClientDisconnected that controller is gone and reading it crashes.
    public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event)
    {
        var player = @event.UserIdPlayer;
        if (player != null && !player.IsFakeClient)
            Rules.SendEvent(OnPlayerDisconnectedEvent.Create(player));
        return HookResult.Continue;
    }
}
