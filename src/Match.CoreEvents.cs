/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Get5.Events;
using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.ProtobufDefinitions;

namespace Match;

public partial class Match
{
    public void OnConVarValueChanged(IOnConVarValueChanged @event)
    {
        switch (@event.ConVarName)
        {
            case "match_bots":
                HandleBotsChanged();
                return;
            case "match_matchmaking":
                HandleIsMatchmakingChanged();
                return;
        }
    }

    public void OnMapLoad(IOnMapLoadEvent @event)
    {
        PendingInternalPush = true;
    }

    public void OnTick()
    {
        if (PendingInternalPush)
        {
            PendingInternalPush = false;
            OnConfigsExecuted();
        }
    }

    public void OnConfigsExecuted()
    {
        HandleBotsChanged();
        HandleIsMatchmakingChanged();
        // A level change after the intermission skips the round prestart that ends the map, so a
        // pending map end is finished on the next map.
        if (Rules.MapEndResult != null && Rules.State is ActiveMatchState state)
            state.OnMapEnd();
        else if (Rules.State is SeriesEndedState)
            Rules.State.Load();
        else
            Rules.SetState(Rules.IsSeriesStarted ? new ReadyupWarmupState() : new NoneState());
    }

    public void OnClientSteamAuthorize(IOnClientSteamAuthorizeEvent @event)
    {
        var player = Core.PlayerManager.GetPlayer(@event.PlayerId);
        if (player != null && !player.IsFakeClient)
        {
            if (Rules.State is SeriesEndedState)
            {
                player.Kick(
                    Rules.SeriesEndedKickReason,
                    ENetworkDisconnectionReason.NETWORK_DISCONNECT_REJECT_RESERVED_FOR_LOBBY
                );
                return;
            }
            var playerState = player.GetState();
            if (playerState != null)
            {
                if (playerState.Name == "")
                    playerState.Name = player.Controller.PlayerName;
                playerState.Handle = player;
            }
            else if (
                !player.IsFakeClient
                && ConVars.IsMatchmaking.Value
                && ConVars.IsMatchmakingKick.Value
                && !Core.Permission.PlayerHasPermissions(player.SteamID, ["@css/root"])
            )
                player.Kick(
                    "Match is reserved for a lobby.",
                    ENetworkDisconnectionReason.NETWORK_DISCONNECT_REJECT_RESERVED_FOR_LOBBY
                );
            Rules.SendEvent(OnPlayerConnectedEvent.Create(player));
        }
    }

    public void OnClientDisconnected(IOnClientDisconnectedEvent @event)
    {
        var player = Core.PlayerManager.GetPlayer(@event.PlayerId);
        if (player != null && !player.IsFakeClient)
            player.GetState()?.Handle = null;
    }
}
