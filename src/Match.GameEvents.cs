/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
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
            PlayerSayEvent.Create(player, @event.TeamOnly ? "say_team" : "say", message)
        );
        return HookResult.Continue;
    }

    public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event)
    {
        var player = @event.UserIdPlayer;
        if (player == null)
            return HookResult.Continue;
        if (!player.IsFakeClient)
            Rules.SendEvent(PlayerDisconnectedEvent.Create(player));
        // The states react to this event too, and need to know that the player is gone.
        player.GetState()?.Handle = null;
        return HookResult.Continue;
    }
}
