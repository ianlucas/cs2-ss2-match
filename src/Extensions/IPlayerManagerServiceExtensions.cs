/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.ProtobufDefinitions;

namespace Match;

public static class IPlayerManagerServiceExtensions
{
    extension(IPlayerManagerService self)
    {
        public IPlayer? GetPlayerFromSteamID(ulong steamID)
        {
            return self.GetAllPlayers().FirstOrDefault(p => p.SteamID == steamID);
        }

        public IEnumerable<IPlayer> GetAliveInTeam(Team team)
        {
            return self.GetAlive().Where(p => p.Controller.Team == team);
        }

        public IEnumerable<IPlayer> GetPlayersInTeams()
        {
            return self.GetActualPlayers()
                .Where(p => p.Pawn?.TeamNum == (int)Team.CT || p.Pawn?.TeamNum == (int)Team.T);
        }

        public IEnumerable<IPlayer> GetActualPlayers()
        {
            return self.GetAllValidPlayers().Where(p => !p.IsFakeClient);
        }

        public int GetOccupiedSlots()
        {
            return self.GetAllPlayers().Count(p => p.Slot < self.MaxPlayers);
        }

        public void KickAllBots(string reason)
        {
            foreach (var player in self.GetAllValidPlayers())
                if (player.IsBot())
                    player.Kick(reason, ENetworkDisconnectionReason.NETWORK_DISCONNECT_KICKED);
        }

        // Players still loading are not valid yet, but have to go too.
        public void KickAllPlayersExceptAdmins(string reason)
        {
            foreach (var player in self.GetAllPlayers())
                if (!player.IsFakeClient && !player.IsRootAdmin())
                    player.Kick(
                        reason,
                        ENetworkDisconnectionReason.NETWORK_DISCONNECT_REJECT_RESERVED_FOR_LOBBY
                    );
        }

        public void UpdateScoreboard()
        {
            Runtime.Core.GameEvent.Fire<EventNextlevelChanged>();
        }

        public void RemovePlayerClans()
        {
            bool didUpdatePlayers = false;
            foreach (var player in self.GetActualPlayers())
                if (player.SetPlayerClan(""))
                    didUpdatePlayers = true;
            if (didUpdatePlayers)
                self.UpdateScoreboard();
        }

        public void SendChatRepeat(string message, int amount = 3)
        {
            for (var n = 0; n < amount; n++)
                self.SendChat(message);
        }
    }
}
