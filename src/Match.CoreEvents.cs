/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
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
                OnBotsChanged();
                return;
            case "match_mode":
                OnModeChanged();
                return;
            case "match_reserved_kick_idle":
                OnReservedKickIdleChanged();
                return;
        }
    }

    private void OnBotsChanged()
    {
        if (ConVars.IsBots.Value)
            _didKickBots = false;
    }

    private void OnModeChanged()
    {
        if (!Rules.IsReserved && ConVars.Mode.Value != "scrim")
            Runtime.Log(
                $"Unknown match_mode \"{ConVars.Mode.Value}\", using \"scrim\".",
                force: true
            );
        // A match that is being played isn't interrupted, the next one uses the new mode.
        if (!_isMapStarting && !Rules.IsSeriesStarted)
            Rules.WaitForNextMatch();
    }

    private void OnReservedKickIdleChanged()
    {
        if (Rules.State is IdleState && Rules.IsClosed)
            Core.PlayerManager.KickAllHumans(Rules.ClosedKickReason);
    }

    public void OnMapLoad(IOnMapLoadEvent @event)
    {
        _isMapStarting = true;
    }

    public void OnTick()
    {
        if (_isMapStarting)
        {
            _isMapStarting = false;
            OnMapStarted();
        }
    }

    private void OnMapStarted()
    {
        OnBotsChanged();
        // A level change after the intermission skips the round prestart that finishes the map, so
        // it's finished here.
        if (Rules.MapEndResult != null)
            Rules.FinishMap();
        else
            Rules.ResumeSeries();
    }

    public void OnClientSteamAuthorize(IOnClientSteamAuthorizeEvent @event)
    {
        var player = Core.PlayerManager.GetPlayer(@event.PlayerId);
        if (player == null || player.IsFakeClient)
            return;
        if (Rules.IsClosed)
        {
            player.Kick(
                Rules.ClosedKickReason,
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
        Rules.SendEvent(PlayerConnectedEvent.Create(player));
    }

    public void OnClientDisconnected(IOnClientDisconnectedEvent @event)
    {
        var player = Core.PlayerManager.GetPlayer(@event.PlayerId);
        if (player != null && !player.IsFakeClient)
            player.GetState()?.Handle = null;
    }
}
