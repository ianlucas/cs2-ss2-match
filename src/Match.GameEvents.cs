/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Get5.Events;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.ProtobufDefinitions;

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

    // Other plugins can take a while to tell who is an admin after Steam authorizes them, so this
    // waits until they finish loading. Before that, they have no team.
    public HookResult OnPlayerConnectFull(EventPlayerConnectFull @event)
    {
        var player = @event.UserIdPlayer;
        if (
            Rules.State is SeriesEndedState
            && player != null
            && !player.IsFakeClient
            && !player.IsRootAdmin()
        )
            player.Kick(
                Rules.SeriesEndedKickReason,
                ENetworkDisconnectionReason.NETWORK_DISCONNECT_REJECT_RESERVED_FOR_LOBBY
            );
        return HookResult.Continue;
    }

    public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event)
    {
        var player = @event.UserIdPlayer;
        if (player != null && !player.IsFakeClient)
            Rules.SendEvent(OnPlayerDisconnectedEvent.Create(player));
        return HookResult.Continue;
    }
}
